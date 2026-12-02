using EquipmentBooking.Api.Common.RateLimiting;
using EquipmentBooking.Api.Common.Security;
using EquipmentBooking.Application.Assistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EquipmentBooking.Api.Controllers;

/// <summary>AI assistant that finds equipment from a request in ordinary language.</summary>
[ApiController]
[Route("api/v1/assistant")]
[Produces("application/json")]
[Tags("Assistant")]
public sealed class AssistantController : ControllerBase
{
    private readonly AssistantService _assistant;

    public AssistantController(AssistantService assistant)
    {
        _assistant = assistant;
    }

    /// <summary>Sends the conversation and returns the reply of the assistant with the catalogue items it looked up.</summary>
    [HttpPost("replies")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<AssistantReply>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AssistantReply>> Reply(AssistantRequest request, CancellationToken cancellationToken) =>
        Ok(await _assistant.ReplyAsync(request, cancellationToken));

    /// <summary>Returns usage metrics of the assistant since the start of the API instance.</summary>
    [HttpGet("metrics")]
    [Authorize(Policy = AuthorizationPolicies.Administrator)]
    [ProducesResponseType<AssistantMetricsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public ActionResult<AssistantMetricsResponse> Metrics() => Ok(_assistant.GetMetrics());
}
