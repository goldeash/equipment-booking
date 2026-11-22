namespace EquipmentBooking.Api.Common.Hosting;

/// <summary>Body of the health check endpoints.</summary>
/// <param name="Status">Healthy, Degraded or Unhealthy.</param>
/// <param name="Version">Version of the running build.</param>
public sealed record HealthResponse(string Status, string Version);
