using EquipmentBooking.Application.Assistant;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

namespace EquipmentBooking.Application.Tests.Assistant;

public sealed class AssistantMetricsTests
{
    [Fact]
    public void Metrics_count_outcomes_times_tokens_tools_and_purpose_checks()
    {
        var metrics = new AssistantMetrics(new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero)));

        metrics.RecordMessage();
        metrics.RecordAnswer(1000, usedFallback: false, 100, 20, ["search_catalogue", "get_item_details"]);
        metrics.RecordMessage();
        metrics.RecordAnswer(3000, usedFallback: true, 200, 40, ["search_catalogue"]);
        metrics.RecordMessage();
        metrics.RecordRefusal();
        metrics.RecordMessage();
        metrics.RecordFailure();
        metrics.RecordPurposeCheck("match");
        metrics.RecordPurposeCheck("match");
        metrics.RecordPurposeCheck("no_match");
        metrics.RecordCorrection(resolved: true);
        metrics.RecordCorrection(resolved: false);

        var snapshot = metrics.Snapshot();

        snapshot.Messages.ShouldBe(4);
        snapshot.Answered.ShouldBe(2);
        snapshot.Refused.ShouldBe(1);
        snapshot.Failed.ShouldBe(1);
        snapshot.FallbackAnswers.ShouldBe(1);
        snapshot.CorrectedAnswers.ShouldBe(2);
        snapshot.UnresolvedAnswers.ShouldBe(1);
        snapshot.AverageResponseMilliseconds.ShouldBe(2000);
        snapshot.MaxResponseMilliseconds.ShouldBe(3000);
        snapshot.InputTokens.ShouldBe(300);
        snapshot.OutputTokens.ShouldBe(60);
        snapshot.ToolCalls.First().ShouldBe(new KeyValuePair<string, long>("search_catalogue", 2));
        snapshot.PurposeChecks["match"].ShouldBe(2);
        snapshot.Since.ShouldBe(new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void An_empty_snapshot_has_zero_average()
    {
        new AssistantMetrics(TimeProvider.System).Snapshot().AverageResponseMilliseconds.ShouldBe(0);
    }
}
