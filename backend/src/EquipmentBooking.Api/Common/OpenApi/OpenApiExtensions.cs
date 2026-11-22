using System.Text.Json.Serialization;
using Scalar.AspNetCore;

namespace EquipmentBooking.Api.Common.OpenApi;

public static class OpenApiExtensions
{
    public const string DocumentName = "v1";

    /// <summary>
    /// Registers the OpenAPI document with its metadata, error responses, security and examples. Numbers are
    /// strict JSON numbers, so the document describes integers and decimals without string alternatives.
    /// </summary>
    public static IServiceCollection AddApiOpenApi(this IServiceCollection services)
    {
        services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options => options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        services.AddOpenApi(DocumentName, options =>
        {
            options.AddSchemaTransformer<LocalTimeSchemaTransformer>();
            options.AddSchemaTransformer<EnumSchemaTransformer>();
            options.AddSchemaTransformer<SchemaExampleTransformer>();
            options.AddDocumentTransformer<ApiDocumentTransformer>();
        });
        return services;
    }

    /// <summary>Serves the OpenAPI document and the interactive reference at /docs.</summary>
    public static WebApplication MapApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi("/openapi/{documentName}.json").AllowAnonymous();
        app.MapScalarApiReference("/docs", options => options
            .WithTitle("Equipment Booking API")
            .WithOpenApiRoutePattern("/openapi/{documentName}.json")
            .AddPreferredSecuritySchemes(ApiDocumentTransformer.BearerScheme)
            .HideDeveloperTools()
            .DisableAgent()
            .DisableMcp())
            .AllowAnonymous();
        return app;
    }
}
