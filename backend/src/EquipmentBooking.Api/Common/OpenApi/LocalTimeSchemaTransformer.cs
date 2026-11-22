using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Describes <see cref="TimeOnly"/> values as local times "HH:mm:ss". The OpenAPI format "time" would require
/// a time zone offset, which a local return time of the organisation does not have.
/// </summary>
internal sealed class LocalTimeSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type == typeof(TimeOnly))
        {
            schema.Format = null;
            schema.Pattern = "^([01][0-9]|2[0-3]):[0-5][0-9]:[0-5][0-9]$";
        }

        return Task.CompletedTask;
    }
}
