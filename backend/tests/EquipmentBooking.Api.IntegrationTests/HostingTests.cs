using System.Net;
using EquipmentBooking.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Shouldly;

namespace EquipmentBooking.Api.IntegrationTests;

public sealed class HostingTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string IndexHtml = "<!doctype html><title>Equipment Booking</title><div id=\"root\"></div>";

    [Fact]
    public async Task Health_check_reports_the_status_and_the_version()
    {
        var response = await Factory.CreateHttpsClient().GetAsync("/health/live", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("status").GetString().ShouldBe("Healthy");
        body.GetProperty("version").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/bookings/12")]
    public async Task The_root_and_client_routes_of_the_spa_return_the_index_page_without_caching(string path)
    {
        using var webRoot = new TemporaryWebRoot(IndexHtml);
        using var client = CreateClientWithWebRoot(webRoot.Path);

        var response = await client.GetAsync(path, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        response.Headers.CacheControl!.NoCache.ShouldBeTrue();
        (await response.Content.ReadAsStringAsync(Cancellation)).ShouldBe(IndexHtml);
    }

    [Fact]
    public async Task Hashed_assets_of_the_spa_are_cached_for_a_year()
    {
        using var webRoot = new TemporaryWebRoot(IndexHtml);
        webRoot.AddFile("assets/index-3f2a1b.js", "console.log('app');");
        using var client = CreateClientWithWebRoot(webRoot.Path);

        var response = await client.GetAsync("/assets/index-3f2a1b.js", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.MaxAge.ShouldBe(TimeSpan.FromDays(365));
    }

    [Theory]
    [InlineData("/api/v1/unknown")]
    [InlineData("/assets/missing.js")]
    public async Task Unknown_api_routes_and_missing_files_do_not_return_the_index_page(string path)
    {
        using var webRoot = new TemporaryWebRoot(IndexHtml);
        using var client = CreateClientWithWebRoot(webRoot.Path);

        var response = await client.GetAsync(path, Cancellation);

        response.IsSuccessStatusCode.ShouldBeFalse();
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    private HttpClient CreateClientWithWebRoot(string webRootPath) =>
        Factory.WithWebHostBuilder(builder => builder.UseWebRoot(webRootPath))
            .CreateClient(new() { BaseAddress = new Uri("https://localhost") });

    private sealed class TemporaryWebRoot : IDisposable
    {
        public TemporaryWebRoot(string indexHtml)
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"eb-wwwroot-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
            AddFile("index.html", indexHtml);
        }

        public string Path { get; }

        public void AddFile(string relativePath, string content)
        {
            var file = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
        }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
