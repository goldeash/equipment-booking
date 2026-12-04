using System.Collections.Concurrent;

namespace EquipmentBooking.Application.Assistant;

/// <summary>Thread safe usage counters of the assistant, kept in memory for the dashboard of administrators.</summary>
public sealed class AssistantMetrics
{
    private readonly DateTimeOffset _since;
    private readonly ConcurrentDictionary<string, long> _toolCalls = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, long> _purposeChecks = new(StringComparer.Ordinal);
    private long _messages;
    private long _answered;
    private long _refused;
    private long _failed;
    private long _fallbacks;
    private long _corrected;
    private long _unresolved;
    private long _totalMilliseconds;
    private long _maxMilliseconds;
    private long _inputTokens;
    private long _outputTokens;

    public AssistantMetrics(TimeProvider timeProvider)
    {
        _since = timeProvider.GetUtcNow();
    }

    public void RecordMessage() => Interlocked.Increment(ref _messages);

    public void RecordRefusal() => Interlocked.Increment(ref _refused);

    public void RecordFailure() => Interlocked.Increment(ref _failed);

    public void RecordAnswer(long milliseconds, bool usedFallback, long? inputTokens, long? outputTokens, IEnumerable<string> tools)
    {
        Interlocked.Increment(ref _answered);
        if (usedFallback)
        {
            Interlocked.Increment(ref _fallbacks);
        }

        Interlocked.Add(ref _totalMilliseconds, milliseconds);
        Interlocked.Add(ref _inputTokens, inputTokens ?? 0);
        Interlocked.Add(ref _outputTokens, outputTokens ?? 0);
        long current;
        do
        {
            current = Interlocked.Read(ref _maxMilliseconds);
        }
        while (milliseconds > current && Interlocked.CompareExchange(ref _maxMilliseconds, milliseconds, current) != current);

        foreach (var tool in tools)
        {
            _toolCalls.AddOrUpdate(tool, 1, (_, count) => count + 1);
        }
    }

    public void RecordCorrection(bool resolved)
    {
        Interlocked.Increment(ref _corrected);
        if (!resolved)
        {
            Interlocked.Increment(ref _unresolved);
        }
    }

    public void RecordPurposeCheck(string result) => _purposeChecks.AddOrUpdate(result, 1, (_, count) => count + 1);

    public AssistantMetricsResponse Snapshot()
    {
        var answered = Interlocked.Read(ref _answered);
        return new AssistantMetricsResponse(
            _since,
            Interlocked.Read(ref _messages),
            answered,
            Interlocked.Read(ref _refused),
            Interlocked.Read(ref _failed),
            Interlocked.Read(ref _fallbacks),
            Interlocked.Read(ref _corrected),
            Interlocked.Read(ref _unresolved),
            answered == 0 ? 0 : Interlocked.Read(ref _totalMilliseconds) / answered,
            Interlocked.Read(ref _maxMilliseconds),
            Interlocked.Read(ref _inputTokens),
            Interlocked.Read(ref _outputTokens),
            _toolCalls.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => pair.Value),
            _purposeChecks.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => pair.Value));
    }
}
