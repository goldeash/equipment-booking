using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using EquipmentBooking.Api.Common.Security;
using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Completes the generated OpenAPI document: metadata, tags, security schemes, the problem details model and,
/// for every operation, its security requirement, all error responses with their codes and examples, the
/// media types and camelCase query parameters. The document generation fails when an operation declares an
/// error status that is not documented, so the specification cannot silently miss an error.
/// </summary>
internal sealed class ApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string BearerScheme = "bearerAuth";
    public const string RefreshCookieScheme = "refreshCookie";

    private const string ProblemSchema = "ProblemDetails";
    private const string ProblemMediaType = "application/problem+json";
    private const string JsonMediaType = "application/json";

    private static readonly JsonSerializerOptions ExampleJson = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<string, string> TagDescriptions = new Dictionary<string, string>
    {
        ["Authentication"] = "Sign in with e-mail and password, refresh the session with the refresh token cookie and sign out.",
        ["Current user"] = "Profile, own bookings and in-app notifications of the signed in user.",
        ["Equipment"] = "Catalogue search, item details, booked periods and item history; administrators manage items.",
        ["Bookings"] = "Requests for an item for a date range: create, view, change dates, cancel, decide, issue and return.",
        ["Approval queue"] = "Requests of the manager's department that were routed for a manual decision.",
        ["Approval assessments"] = "Decision log of the approval route with the result and compared values of every policy check.",
        ["Loans"] = "Loans for administrators: ready to issue, issued and overdue.",
        ["Maintenance"] = "Maintenance records of an item; out of service periods block bookings.",
        ["Categories"] = "Equipment categories with loan limits, usage guidelines and approval switches.",
        ["Reference data"] = "Locations, departments, features, item conditions and maintenance types.",
        ["Settings"] = "Organisation wide approval settings: low value threshold, automatic approval, retention and return time.",
        ["Users"] = "User accounts, roles, departments and passwords, managed by administrators.",
        ["Assistant"] = "AI assistant that finds equipment from a request in ordinary language with read only catalogue tools; usage metrics for administrators.",
    };

    private static readonly IReadOnlyDictionary<int, string> ProblemTypes = new Dictionary<int, string>
    {
        [400] = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        [401] = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        [403] = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        [404] = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        [409] = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        [422] = "https://tools.ietf.org/html/rfc4918#section-11.2",
        [500] = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
        [503] = "https://tools.ietf.org/html/rfc9110#section-15.6.4",
    };

    private static readonly IReadOnlyDictionary<int, string> StatusNames = new Dictionary<int, string>
    {
        [400] = "Bad request",
        [401] = "Unauthorized",
        [403] = "Forbidden",
        [404] = "Not found",
        [409] = "Conflict",
        [422] = "Business rule violated",
        [429] = "Too many requests",
        [500] = "Unexpected error",
        [503] = "Service unavailable",
    };

    private readonly JsonSerializerOptions _json;

    public ApiDocumentTransformer(IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> options)
    {
        _json = options.Value.JsonSerializerOptions;
    }

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        DescribeDocument(document);
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        document.Components.Schemas[ProblemSchema] = CreateProblemSchema();
        DescribeReferencedItems(document);
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            [BearerScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Access token from `POST /api/v1/auth/sessions`, valid for 15 minutes. Send it as `Authorization: Bearer <token>`.",
            },
            [RefreshCookieScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = RefreshTokenCookie.Name,
                Description = "HttpOnly refresh token cookie set by the sign in; sent by the browser only to /api/v1/auth. Scripts cannot read it.",
            },
        };

        var documented = new HashSet<string>(StringComparer.Ordinal);
        foreach (var description in context.DescriptionGroups.SelectMany(group => group.Items))
        {
            var path = "/" + description.RelativePath!.TrimEnd('/');
            var method = description.HttpMethod ?? string.Empty;
            if (document.Paths?.TryGetValue(path, out var pathItem) != true
                || pathItem!.Operations?.TryGetValue(new HttpMethod(method), out var operation) != true)
            {
                continue;
            }

            var key = $"{method} {path}";
            documented.Add(key);
            DescribeOperation(document, operation!, description, key);
            AddOperationExample(operation!, key);
        }

        var unknown = ErrorCatalogue.Keys.Except(documented).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException($"The error catalogue refers to unknown operations: {string.Join(", ", unknown)}.");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// The generator drops the XML description of a required property that refers to another model, so the
    /// description of the booked item is set on the reference here.
    /// </summary>
    private static void DescribeReferencedItems(OpenApiDocument document)
    {
        var descriptions = new Dictionary<string, string>
        {
            ["ApprovalQueueItem"] = "Requested item.",
            ["BookingDetails"] = "Booked item.",
            ["BookingSummary"] = "Booked item.",
            ["LoanListItem"] = "Booked item.",
        };
        foreach (var (model, description) in descriptions)
        {
            if (document.Components!.Schemas!.TryGetValue(model, out var schema) && schema is OpenApiSchema concrete && concrete.Properties is { } properties)
            {
                properties["item"] = new OpenApiSchemaReference("BookingItemInfo", document) { Description = description };
            }
        }
    }

    private static void DescribeDocument(OpenApiDocument document)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Equipment Booking API",
            Version = "1.2.1",
            Description = "REST API of the equipment reservation and inventory management system. Employees search the catalogue and "
                + "request items for date ranges, department managers decide routed requests, administrators issue and receive items "
                + "and manage the catalogue. All requests and responses use JSON; errors follow RFC 9457 problem details with a stable "
                + "\"code\" field. Guides, a tutorial and the error taxonomy are in docs/api of the repository.",
        };
        document.Servers =
        [
            new OpenApiServer { Url = "/", Description = "The server that serves this document, for example http://localhost:5186 in development" },
        ];

        foreach (var tag in document.Tags ?? new HashSet<OpenApiTag>())
        {
            tag.Description = TagDescriptions.TryGetValue(tag.Name ?? string.Empty, out var text)
                ? text
                : throw new InvalidOperationException($"The tag '{tag.Name}' has no description.");
        }
    }

    private static void DescribeOperation(OpenApiDocument document, OpenApiOperation operation, ApiDescription description, string key)
    {
        var metadata = description.ActionDescriptor.EndpointMetadata;
        var anonymous = metadata.OfType<IAllowAnonymous>().Any();
        var role = metadata.OfType<IAuthorizeData>().Select(data => data.Policy).FirstOrDefault(policy => policy is not null) switch
        {
            AuthorizationPolicies.Administrator => "administrator",
            AuthorizationPolicies.Manager => "manager",
            _ => null,
        };

        var access = anonymous ? "No access token required." : role is null ? "Requires a signed in user." : $"Requires the role {role}.";
        operation.Description = string.IsNullOrWhiteSpace(operation.Description) ? access : $"{operation.Description}\n\n{access}";

        if (!anonymous)
        {
            operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [] }];
        }
        else if (key.EndsWith("/auth/sessions/refresh", StringComparison.Ordinal))
        {
            operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(RefreshCookieScheme, document)] = [] }];
        }
        else
        {
            operation.Security = [];
        }

        var errors = ErrorCatalogue.For(key).ToList();
        if (!anonymous && errors.All(error => error.Status != 401))
        {
            errors.Add(ErrorCatalogue.Unauthorized);
        }

        if (role is not null)
        {
            errors.Add(ErrorCatalogue.Forbidden);
        }

        errors.Add(ErrorCatalogue.RateLimited);
        errors.Add(ErrorCatalogue.Unexpected);

        operation.Responses ??= [];
        var declared = operation.Responses.Keys.Where(status => status.StartsWith('4') || status.StartsWith('5')).ToList();
        var missing = declared.Where(status => errors.All(error => error.Status.ToString(System.Globalization.CultureInfo.InvariantCulture) != status)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"{key} declares the status {string.Join(", ", missing)} without documented errors.");
        }

        foreach (var group in errors.GroupBy(error => error.Status).OrderBy(group => group.Key))
        {
            var status = group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var codes = string.Join('\n', group.Select(error => error.Detail is null ? $"- `{error.Code}`" : $"- `{error.Code}`: {error.Detail}").Distinct());
            var media = new OpenApiMediaType
            {
                Schema = new OpenApiSchemaReference(ProblemSchema, document),
                Examples = group
                    .GroupBy(error => error.Code)
                    .ToDictionary(
                        byCode => byCode.Key,
                        byCode => (IOpenApiExample)new OpenApiExample { Summary = byCode.First().Detail ?? StatusNames[group.Key], Value = CreateProblemExample(byCode.First(), description) }),
            };
            operation.Responses[status] = new OpenApiResponse
            {
                Description = $"{StatusNames[group.Key]}. Error codes:\n\n{codes}",
                Content = new Dictionary<string, OpenApiMediaType> { [ProblemMediaType] = media },
            };
        }

        if (operation.RequestBody is OpenApiRequestBody body && body.Content is { } content && content.ContainsKey(JsonMediaType))
        {
            foreach (var mediaType in content.Keys.Where(mediaType => mediaType != JsonMediaType).ToList())
            {
                content.Remove(mediaType);
            }
        }

        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter.In == ParameterLocation.Query && parameter.Name is { Length: > 0 } name)
            {
                parameter.Name = char.ToLowerInvariant(name[0]) + name[1..];
                DescribePagingParameter(parameter);
                if (AllowedValues.QueryParameters.TryGetValue($"{key} {parameter.Name}", out var values) && parameter.Schema is OpenApiSchema schema)
                {
                    schema.Enum = [.. values.Select(value => (JsonNode)JsonValue.Create(value))];
                }
            }

            if (parameter.In == ParameterLocation.Path && string.IsNullOrWhiteSpace(parameter.Description))
            {
                parameter.Description = DescribePathParameter(key, parameter.Name);
            }
        }

        DescribeHeaders(operation, key);
    }

    /// <summary>Paging parameters are inherited by every list query, so their description and limits are set here.</summary>
    private static void DescribePagingParameter(OpenApiParameter parameter)
    {
        if (parameter.Schema is not OpenApiSchema schema)
        {
            return;
        }

        if (parameter.Name == "page")
        {
            parameter.Description = "Page number, starting at 1.";
            schema.Minimum = "1";
            schema.Default = JsonValue.Create(1);
        }
        else if (parameter.Name == "pageSize")
        {
            parameter.Description = "Number of items per page, 1 to 100.";
            schema.Minimum = "1";
            schema.Maximum = "100";
            schema.Default = JsonValue.Create(20);
        }
    }

    /// <summary>
    /// Documents the response headers: the correlation id of every response, the location of created resources
    /// and the refresh token cookie of the authentication endpoints. A 204 response has no body.
    /// </summary>
    private static void DescribeHeaders(OpenApiOperation operation, string key)
    {
        foreach (var (status, value) in operation.Responses ?? [])
        {
            if (value is not OpenApiResponse response)
            {
                continue;
            }

            response.Headers ??= new Dictionary<string, IOpenApiHeader>();
            response.Headers["X-Correlation-ID"] = new OpenApiHeader
            {
                Description = "Correlation id of the request; the same value as traceId in error responses.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            };

            if (status == "201")
            {
                response.Headers["Location"] = new OpenApiHeader
                {
                    Description = "URL of the created resource.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri-reference" },
                };
            }

            if (status == "204")
            {
                response.Content = null;
                response.Description = "No content.";
            }

            var setsCookie = status == "200" && (key == "POST /api/v1/auth/sessions" || key == "POST /api/v1/auth/sessions/refresh");
            var deletesCookie = status == "204" && key == "DELETE /api/v1/auth/sessions/current";
            if (setsCookie || deletesCookie)
            {
                response.Headers["Set-Cookie"] = new OpenApiHeader
                {
                    Description = setsCookie
                        ? $"New refresh token: `{RefreshTokenCookie.Name}=<token>; Path={RefreshTokenCookie.Path}; Secure; HttpOnly; SameSite=Strict`, valid 7 days."
                        : $"Deletes the refresh token cookie `{RefreshTokenCookie.Name}` (expiry in the past).",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                };
            }
        }

    }

    /// <summary>Replaces the model example of the success response with the state that this operation produces.</summary>
    private void AddOperationExample(OpenApiOperation operation, string key)
    {
        if (!SchemaExamples.TryGetForOperation(key, out var example))
        {
            return;
        }

        var success = operation.Responses?.FirstOrDefault(response => response.Key.StartsWith('2')).Value as OpenApiResponse;
        if (success?.Content?.TryGetValue(JsonMediaType, out var media) != true)
        {
            throw new InvalidOperationException($"{key} has no JSON success response for its example.");
        }

        media!.Examples = new Dictionary<string, IOpenApiExample>
        {
            [example.Name] = new OpenApiExample { Summary = $"Booking after the operation: {example.Name}", Value = JsonSerializer.SerializeToNode(example.Value, example.Value.GetType(), _json) },
        };
    }

    private static string DescribePathParameter(string key, string? name)
    {
        if (name == "itemId")
        {
            return "Identifier of the equipment item.";
        }

        var resource = key.Split('/') switch
        {
            var segments when segments.Contains("notifications") => "notification",
            var segments when segments.Contains("bookings") => "booking",
            var segments when segments.Contains("equipment") => "equipment item",
            var segments when segments.Contains("categories") => "category",
            var segments when segments.Contains("users") => "user",
            _ => "resource",
        };
        return $"Identifier of the {resource}.";
    }

    private static JsonNode CreateProblemExample(DocumentedError error, ApiDescription description)
    {
        var path = description.RelativePath!;
        var id = path.Contains("notifications", StringComparison.Ordinal) ? "5120"
            : path.StartsWith("api/v1/equipment", StringComparison.Ordinal) ? "46"
            : path.StartsWith("api/v1/users", StringComparison.Ordinal) ? "14"
            : path.StartsWith("api/v1/categories", StringComparison.Ordinal) ? "3"
            : "1245";
        var instance = "/" + path.Replace("{id}", id, StringComparison.Ordinal).Replace("{itemId}", "46", StringComparison.Ordinal);
        var problem = new JsonObject();
        if (ProblemTypes.TryGetValue(error.Status, out var type))
        {
            problem["type"] = type;
        }

        problem["title"] = error.Title;
        problem["status"] = error.Status;
        if (error.Detail is not null)
        {
            problem["detail"] = error.Detail;
        }

        problem["instance"] = instance;
        foreach (var (name, value) in error.Extensions ?? new Dictionary<string, object?>())
        {
            problem[name] = JsonSerializer.SerializeToNode(value, ExampleJson);
        }

        problem["code"] = error.Code;
        problem["traceId"] = "0f8fad5bd9cb469fa165700aba2e1b8c";
        return problem;
    }

    private static OpenApiSchema CreateProblemSchema()
    {
        static OpenApiSchema Text(string description, JsonSchemaType type = JsonSchemaType.String) => new() { Type = type, Description = description };

        var codes = typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Concat(typeof(DomainErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .Select(code => (JsonNode)JsonValue.Create(code))
            .ToList();

        var period = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["startDate"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" },
                ["endDate"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" },
            },
        };

        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = "RFC 9457 problem details. \"code\" is a stable machine readable error code; \"detail\" is a message for people "
                + "and may change. Validation errors list the messages per field in \"errors\"; booking and maintenance conflicts add details.",
            Required = new HashSet<string> { "title", "status", "code", "traceId" },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["type"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri", Description = "Reference to the HTTP status definition." },
                ["title"] = Text("Short summary of the kind of error."),
                ["status"] = Text("HTTP status code.", JsonSchemaType.Integer),
                ["detail"] = Text("Explanation of this occurrence for people; absent for errors raised by the framework."),
                ["instance"] = Text("Path of the request."),
                ["code"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "Stable error code; see docs/api/guides/errors.md.", Enum = codes },
                ["traceId"] = Text("Correlation id of the request, also returned in the X-Correlation-ID header and written to the logs."),
                ["errors"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    Description = "Validation messages per field (camelCase), only for validation.failed.",
                    AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Array, Items = new OpenApiSchema { Type = JsonSchemaType.String } },
                },
                ["conflictingPeriods"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Description = "Booked periods that overlap the requested dates, only for booking.overlap.",
                    Items = period,
                },
                ["affectedBookings"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Description = "Bookings that the maintenance would cancel, only for maintenance.confirmation_required.",
                    Items = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["bookingId"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int64" },
                            ["startDate"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" },
                            ["endDate"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" },
                            ["status"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["requesterName"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                        },
                    },
                },
            },
        };
    }
}
