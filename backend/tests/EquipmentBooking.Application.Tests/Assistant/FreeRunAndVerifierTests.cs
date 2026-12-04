using EquipmentBooking.Application.Assistant;
using EquipmentBooking.Application.Catalogue;
using Shouldly;

namespace EquipmentBooking.Application.Tests.Assistant;

public sealed class FreeRunAndVerifierTests
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 31);

    private static BookedPeriod Booking(int fromDay, int toDay) => new(new DateOnly(2026, 12, fromDay), new DateOnly(2026, 12, toDay), BookedPeriod.BookingKind);

    [Fact]
    public void An_item_without_periods_is_free_for_the_whole_window()
    {
        FreeRun.Within([], Start, End).ShouldBe([new FreeRun(Start, End)]);
        new FreeRun(Start, End).Days.ShouldBe(31);
    }

    [Fact]
    public void Free_runs_lie_between_bookings_and_both_booking_days_are_taken()
    {
        var runs = FreeRun.Within([Booking(5, 7), Booking(9, 13)], Start, End);

        runs.ShouldBe([
            new FreeRun(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 4)),
            new FreeRun(new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 8)),
            new FreeRun(new DateOnly(2026, 12, 14), End),
        ]);
    }

    [Fact]
    public void Back_to_back_and_overlapping_periods_leave_no_free_day_between_them()
    {
        var runs = FreeRun.Within([Booking(3, 6), Booking(7, 10), Booking(9, 12), new BookedPeriod(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 15), BookedPeriod.MaintenanceKind)], Start, End);

        runs.ShouldBe([new FreeRun(Start, new DateOnly(2026, 12, 2)), new FreeRun(new DateOnly(2026, 12, 16), End)]);
    }

    [Fact]
    public void A_period_without_end_blocks_every_later_day()
    {
        var runs = FreeRun.Within([new BookedPeriod(new DateOnly(2026, 12, 10), null, BookedPeriod.OverdueKind), Booking(20, 22)], Start, End);

        runs.ShouldBe([new FreeRun(Start, new DateOnly(2026, 12, 9))]);
    }

    [Fact]
    public void Periods_outside_the_window_are_clipped()
    {
        var runs = FreeRun.Within([new BookedPeriod(new DateOnly(2026, 11, 20), new DateOnly(2026, 12, 2), BookedPeriod.BookingKind), new BookedPeriod(new DateOnly(2026, 12, 30), new DateOnly(2027, 1, 5), BookedPeriod.BookingKind)], Start, End);

        runs.ShouldBe([new FreeRun(new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 29))]);
    }

    [Fact]
    public void Item_mentions_are_read_from_names_with_inventory_numbers_in_brackets()
    {
        var mentions = AssistantAnswerVerifier.Mentions("- **Dell U2723QE** (EQ-MON-001) - free\n- Sony ICD-UX570 (eq-aud-006): USB-C (USB-C), 4K\nTake LG 27UL500 (EQ-MON-002).");

        mentions.Select(mention => (mention.InventoryNumber, mention.NameBefore)).ShouldBe([
            ("EQ-MON-001", "Dell U2723QE"),
            ("EQ-AUD-006", "Sony ICD-UX570"),
            ("EQ-MON-002", "Take LG 27UL500"),
        ]);
    }

    [Theory]
    [InlineData("Dell P2423D", "Dell P2423D", true)]
    [InlineData("Take the Dell P2423D", "Dell P2423D", true)]
    [InlineData("dell p2423d", "Dell P2423D", true)]
    [InlineData("", "Dell P2423D", true)]
    [InlineData("Dell U2723QE", "Dell P2423D", false)]
    [InlineData("Samsung Odyssey G7", "Dell P2423D", false)]
    public void Written_names_are_compared_with_the_name_in_the_database(string written, string actual, bool expected)
    {
        AssistantAnswerVerifier.NamesMatch(written, actual).ShouldBe(expected);
    }

    [Fact]
    public void Wrong_names_are_replaced_with_the_names_from_the_database()
    {
        var issues = new[]
        {
            new AnswerIssue(AnswerIssueKinds.WrongName, "EQ-MON-001", "fix", "Dell U2723QE", "Dell P2423D"),
            new AnswerIssue(AnswerIssueKinds.WrongName, "EQ-MON-002", "fix", "LG 27UL850", "LG 27UL500"),
            new AnswerIssue(AnswerIssueKinds.NotFree, "EQ-MON-003", "fix"),
        };

        var corrected = AssistantAnswerVerifier.CorrectNames("- **Dell U2723QE** (EQ-MON-001)\n- LG 27UL850 (eq-mon-002)\n- Dell U2723QE is a model name", issues);

        corrected.ShouldBe("- **Dell P2423D** (EQ-MON-001)\n- LG 27UL500 (eq-mon-002)\n- Dell U2723QE is a model name");
    }

    [Theory]
    [InlineData("Нужна гарнитура для звонков с клиентами", "- Jabra Evolve2 65 (EQ-HEA-007) - free all week, wireless with noise cancelling.", true)]
    [InlineData("Нужна гарнитура для звонков с клиентами", "- Jabra Evolve2 65 (EQ-HEA-007) - свободна всю неделю, беспроводная.", false)]
    [InlineData("I need a headset for client calls", "- Jabra Evolve2 65 (EQ-HEA-007) - свободна всю неделю, беспроводная.", true)]
    [InlineData("I need a headset for client calls", "- Jabra Evolve2 65 (EQ-HEA-007) - free all week, wireless.", false)]
    [InlineData("EQ-HEA-007?", "- Jabra Evolve2 65 (EQ-HEA-007) - свободна всю неделю, беспроводная.", false)]
    public void An_answer_in_another_language_than_the_question_is_flagged(string question, string reply, bool flagged)
    {
        (AssistantAnswerVerifier.LanguageIssue(question, reply) is not null).ShouldBe(flagged);
    }

    [Theory]
    [InlineData("Следующий запрос может начинаться в тот же день, когда заканчивается предыдущий.", true)]
    [InlineData("вторая бронь должна начинаться в тот же день, когда первая заканчивается", true)]
    [InlineData("Вторая бронь начинается в день окончания первой.", true)]
    [InlineData("The second booking can start on the same day the previous one ends.", true)]
    [InlineData("It may start on the last day of the previous booking.", true)]
    [InlineData("Вторая бронь может начаться на следующий день после окончания первой.", false)]
    [InlineData("The next booking can start the day after the previous one ends.", false)]
    [InlineData("You can pick it up on the same day.", false)]
    public void The_invented_same_day_rule_is_detected(string reply, bool flagged)
    {
        (AssistantAnswerVerifier.RuleIssue(reply) is not null).ShouldBe(flagged);
    }

    [Fact]
    public void The_correction_prompt_lists_every_problem()
    {
        var prompt = AssistantPrompts.CorrectionPrompt(["EQ-MON-001 is called \"Dell P2423D\".", "EQ-MON-007 is not free."]);

        prompt.ShouldContain("- EQ-MON-001 is called \"Dell P2423D\".");
        prompt.ShouldContain("- EQ-MON-007 is not free.");
        prompt.ShouldContain("Do not mention this check.");
    }
}
