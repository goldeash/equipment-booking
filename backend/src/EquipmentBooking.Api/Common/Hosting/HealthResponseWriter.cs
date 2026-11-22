using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace EquipmentBooking.Api.Common.Hosting;

/// <summary>
/// Writes health check results as JSON with the status and the version of the running build, so a
/// deployment can confirm that the new version is the one answering.
/// </summary>
public static class HealthResponseWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var version = context.RequestServices.GetRequiredService<IOptions<HostingOptions>>().Value.Version;
        context.Response.ContentType = "application/json";
        return JsonSerializer.SerializeAsync(
            context.Response.Body,
            new HealthResponse(report.Status.ToString(), version),
            HealthResponseJsonContext.Default.HealthResponse,
            context.RequestAborted);
    }
}
