using System.Text.Json;
using System.Text.Json.Serialization;

namespace EquipmentBooking.Api.Common.Hosting;

/// <summary>Source generated JSON metadata of the health check response.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(HealthResponse))]
public sealed partial class HealthResponseJsonContext : JsonSerializerContext;
