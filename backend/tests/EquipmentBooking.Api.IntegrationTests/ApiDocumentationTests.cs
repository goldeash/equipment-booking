using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using EquipmentBooking.Api.IntegrationTests.Infrastructure;
using EquipmentBooking.Application.Auth;
using EquipmentBooking.Application.Users;
using Shouldly;

namespace EquipmentBooking.Api.IntegrationTests;

/// <summary>The published API specification is complete and the committed file matches the running API.</summary>
public sealed class ApiDocumentationTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly string[] Methods = ["get", "post", "put", "patch", "delete"];

    [Fact]
    public async Task Specification_documents_security_and_errors_of_every_operation()
    {
        var document = await LoadServedDocumentAsync();

        document["components"]!["securitySchemes"]!["bearerAuth"]!["scheme"]!.GetValue<string>().ShouldBe("bearer");
        foreach (var (path, item) in document["paths"]!.AsObject())
        {
            foreach (var method in Methods.Where(method => item![method] is not null))
            {
                var operation = item![method]!;
                var responses = operation["responses"]!.AsObject();
                var name = $"{method.ToUpperInvariant()} {path}";
                responses.ContainsKey("429").ShouldBeTrue(name);
                responses.ContainsKey("500").ShouldBeTrue(name);
                if (operation["security"]!.AsArray().Count > 0 && !path.EndsWith("/refresh", StringComparison.Ordinal))
                {
                    responses.ContainsKey("401").ShouldBeTrue(name);
                }

                foreach (var (status, response) in responses.Where(response => response.Key[0] is '4' or '5'))
                {
                    var examples = response!["content"]!["application/problem+json"]!["examples"]!.AsObject();
                    examples.Count.ShouldBeGreaterThan(0, $"{name} {status}");
                    examples.ShouldAllBe(example => example.Value!["value"]!["code"]!.GetValue<string>() == example.Key);
                }
            }
        }
    }

    [Fact]
    public async Task Committed_specification_matches_the_running_api()
    {
        var served = await LoadServedDocumentAsync();
        var committed = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(FindRepositoryRoot(), "docs", "api", "schemas", "openapi.json"), Cancellation))!;

        JsonNode.DeepEquals(served, committed).ShouldBeTrue("docs/api/schemas/openapi.json is outdated; build the API project to regenerate it.");
    }

    [Fact]
    public async Task Administrator_cannot_remove_the_own_administrator_role()
    {
        var admin = await Factory.SignInAsync(TestData.Administrator);
        var me = await ReadAsync<CurrentUserResponse>(await admin.GetAsync("/api/v1/me", Cancellation));

        var response = await admin.PutAsJsonAsync($"/api/v1/users/{me.Id}", new UpdateUserRequest(me.FullName, "employee", me.DepartmentId, true), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await ReadJsonAsync(response)).GetProperty("code").GetString().ShouldBe("user.self_change_not_allowed");
    }

    private async Task<JsonNode> LoadServedDocumentAsync()
    {
        var response = await Factory.CreateHttpsClient().GetAsync("/openapi/v1.json", Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(Cancellation))!;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "redocly.yaml")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root with redocly.yaml was not found.");
    }
}
