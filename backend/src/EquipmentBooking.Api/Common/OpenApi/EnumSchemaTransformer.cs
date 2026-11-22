using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Adds the allowed values of <see cref="AllowedValues.Properties"/> as an enumeration to string properties
/// and to the items of string arrays. A nullable property also allows null.
/// </summary>
internal sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.JsonPropertyInfo is not { } property
            || !AllowedValues.Properties.TryGetValue($"{property.DeclaringType.Name}.{property.Name}", out var values))
        {
            return Task.CompletedTask;
        }

        var target = schema.Type?.HasFlag(JsonSchemaType.Array) == true && schema.Items is OpenApiSchema items ? items : schema;
        var allowed = values.Select(value => (JsonNode)JsonValue.Create(value)).ToList();
        if (target.Type?.HasFlag(JsonSchemaType.Null) == true)
        {
            allowed.Add(null!);
        }

        target.Enum = allowed;
        return Task.CompletedTask;
    }
}
