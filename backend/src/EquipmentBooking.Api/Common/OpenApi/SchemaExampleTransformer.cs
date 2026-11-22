using System.Collections;
using System.Text.Json;
using EquipmentBooking.Application.Common.Paging;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Adds an example to the schema of every model listed in <see cref="SchemaExamples"/>, to lists of these models
/// and to paged results of them. The examples are serialised with the JSON options of the API, so they look
/// exactly like real requests and responses.
/// </summary>
internal sealed class SchemaExampleTransformer : IOpenApiSchemaTransformer
{
    private readonly JsonSerializerOptions _json;

    public SchemaExampleTransformer(IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> options)
    {
        _json = options.Value.JsonSerializerOptions;
    }

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (TryCreateExample(context.JsonTypeInfo.Type, out var example))
        {
            schema.Examples = [JsonSerializer.SerializeToNode(example, context.JsonTypeInfo.Type, _json)!];
        }

        return Task.CompletedTask;
    }

    private static bool TryCreateExample(Type type, out object example)
    {
        if (SchemaExamples.TryGet(type, out example))
        {
            return true;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PagedResult<>)
            && SchemaExamples.TryGet(type.GetGenericArguments()[0], out var item))
        {
            var items = CreateList(type.GetGenericArguments()[0], item);
            example = Activator.CreateInstance(type, items, 1, PageQuery.DefaultPageSize, 1)!;
            return true;
        }

        var elementType = type.IsArray ? type.GetElementType() : type.IsGenericType ? type.GetGenericArguments().FirstOrDefault() : null;
        if (elementType is not null && typeof(IEnumerable).IsAssignableFrom(type) && type != typeof(string)
            && SchemaExamples.TryGet(elementType, out var element))
        {
            example = CreateList(elementType, element);
            return true;
        }

        return false;
    }

    private static Array CreateList(Type elementType, object item)
    {
        var array = Array.CreateInstance(elementType, 1);
        array.SetValue(item, 0);
        return array;
    }
}
