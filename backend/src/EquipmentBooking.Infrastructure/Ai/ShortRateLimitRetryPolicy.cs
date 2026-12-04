using System.ClientModel.Primitives;
using System.Globalization;

namespace EquipmentBooking.Infrastructure.Ai;

/// <summary>
/// Retries a request once when the provider answers 429 and asks to wait only a short time. The free tier limits
/// tokens per minute and often frees enough capacity within a few seconds; a longer wait is left to the next model
/// of the chain, so the answer time stays bounded. Other failures are never retried here.
/// </summary>
public sealed class ShortRateLimitRetryPolicy : ClientRetryPolicy
{
    public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(3);

    public ShortRateLimitRetryPolicy()
        : base(maxRetries: 1)
    {
    }

    protected override bool ShouldRetry(PipelineMessage message, Exception? exception) =>
        exception is null && message.Response?.Status == 429 && WaitTime(message) is { } wait && wait <= MaxWait;

    protected override ValueTask<bool> ShouldRetryAsync(PipelineMessage message, Exception? exception) =>
        ValueTask.FromResult(ShouldRetry(message, exception));

    protected override TimeSpan GetNextDelay(PipelineMessage message, int tryCount) => WaitTime(message) ?? MaxWait;

    /// <summary>Wait time requested by the provider in the retry-after-ms or retry-after header.</summary>
    public static TimeSpan? WaitTime(PipelineMessage message)
    {
        var headers = message.Response?.Headers;
        if (headers is null)
        {
            return null;
        }

        if (headers.TryGetValue("retry-after-ms", out var milliseconds)
            && double.TryParse(milliseconds, NumberStyles.Float, CultureInfo.InvariantCulture, out var ms))
        {
            return TimeSpan.FromMilliseconds(ms);
        }

        return headers.TryGetValue("retry-after", out var seconds)
            && double.TryParse(seconds, NumberStyles.Float, CultureInfo.InvariantCulture, out var s)
                ? TimeSpan.FromSeconds(s)
                : null;
    }
}
