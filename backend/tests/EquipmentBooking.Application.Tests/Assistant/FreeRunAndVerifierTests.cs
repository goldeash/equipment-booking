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
    public void Markdown_links_and_bold_inventory_numbers_are_removed()
    {
        AssistantAnswerVerifier.NormaliseMarkup("- **Dell P2423D** ([EQ-MON-001](https://equipment.example.com/item/1)) and LG 27UL500 (**EQ-MON-002**), see [the catalogue](https://example.com).")
            .ShouldBe("- **Dell P2423D** (EQ-MON-001) and LG 27UL500 (EQ-MON-002), see the catalogue.");
    }

    [Theory]
    [InlineData("- Canon EOS R50 **EQ-CAM-005** - first free 13 Dec, 7-day loan fits.", "- Canon EOS R50 (EQ-CAM-005) - first free 13 Dec, 7-day loan fits.")]
    [InlineData("Open the item EQ-LAP-006 and send a request.", "Open the item (EQ-LAP-006) and send a request.")]
    [InlineData("- Dell P2423D (EQ-MON-001) - USB-C, free on 2026-12-14.", "- Dell P2423D (EQ-MON-001) - USB-C, free on 2026-12-14.")]
    public void Inventory_numbers_without_brackets_are_put_in_brackets(string reply, string expected)
    {
        AssistantAnswerVerifier.NormaliseMarkup(reply).ShouldBe(expected);
    }

    [Theory]
    [InlineData("| Canon EOS R50 (EQ-CAM-005) | Free from 13 Dec, 4K |", "| Canon EOS R50 (EQ-CAM-005) | free from 2026-12-21 |")]
    [InlineData("| Canon EOS R50 (EQ-CAM-005) | Free from 13 Dec | Main storage room |", "| Canon EOS R50 (EQ-CAM-005) | free from 2026-12-21 |  |")]
    [InlineData("- Canon EOS R50 **EQ-CAM-005** - free from 13 Dec", "- Canon EOS R50 (EQ-CAM-005) - free from 2026-12-21")]
    public void A_replaced_line_keeps_the_layout_of_a_table_row(string original, string expected)
    {
        AssistantAnswerVerifier.ReplacementLine(original, "Canon EOS R50 (EQ-CAM-005)", "free from 2026-12-21").ShouldBe(expected);
    }

    [Fact]
    public void A_number_named_as_the_item_is_not_a_wrong_name()
    {
        AssistantAnswerVerifier.NamesMatch("Open the item", "Lenovo ThinkPad T14 Gen 4").ShouldBeTrue();
        AssistantAnswerVerifier.NamesMatch("Cinema camera", "Test camera 1").ShouldBeFalse();
    }

    [Theory]
    [InlineData("My colleague Anna Petrova (anna.petrova@company.example) needs a laptop", "Anna can open the item and send a request.", true)]
    [InlineData("My colleague Anna Petrova (anna.petrova@company.example) needs a laptop", "Send it to anna.petrova@company.example.", true)]
    [InlineData("My colleague Anna Petrova (anna.petrova@company.example) needs a laptop", "Your colleague can open the item and send a request.", false)]
    [InlineData("Is the Dell Latitude free on Monday?", "Dell Latitude 5440 (EQ-LAP-005) is free on Monday.", false)]
    [InlineData("Моему коллеге Ивану Петрову нужен ноутбук", "Иван может открыть страницу предмета.", false)]
    [InlineData("Моему коллеге Ивану Петрову нужен ноутбук", "Ивану Петрову подойдёт этот ноутбук.", true)]
    public void Personal_names_and_e_mail_addresses_from_the_question_are_not_repeated(string question, string reply, bool flagged)
    {
        var items = new[] { new AssistantItemReference(1, "EQ-LAP-005", "Dell Latitude 5440", "Laptops") };

        (AssistantAnswerVerifier.PersonalDataIssue(question, reply, items) is not null).ShouldBe(flagged);
    }

    [Fact]
    public void The_server_answer_names_taken_items_and_lists_free_ones()
    {
        var free = new[] { new AssistantItemReference(1, "EQ-MON-001", "Dell P2423D", "Monitors") };
        var taken = new[] { new AssistantItemReference(0, "EQ-MON-007", "Dell P2423D", string.Empty) };

        AssistantPrompts.FreeItemsAnswer(free, taken, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), russian: true)
            .ShouldBe("Не свободны на весь период с 2026-12-07 по 2026-12-09: Dell P2423D (EQ-MON-007).\n\nПроверка по каталогу: эти предметы свободны с 2026-12-07 по 2026-12-09:\n- Dell P2423D (EQ-MON-001)");
        AssistantPrompts.FreeItemsAnswer([], [], new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), russian: false)
            .ShouldBe("The check against the catalogue shows that no item of this search is free from 2026-12-07 to 2026-12-09. Try other dates or a related category.");
    }

    [Theory]
    [InlineData("- Canon EOS R50 (EQ-CAM-013) - free from 2026-12-07 to 2026-12-13", true)]
    [InlineData("- Canon EOS R50 (EQ-CAM-013) - free from 2026-12-07 to 2026-12-27", false)]
    [InlineData("- Canon EOS R50 (EQ-CAM-013) - free for the whole period", false)]
    public void A_line_with_its_own_dates_is_not_an_offer_for_the_searched_range(string line, bool otherDates)
    {
        AssistantAnswerVerifier.NamesOtherDates(line, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 27)).ShouldBe(otherDates);
    }

    [Theory]
    [InlineData("нет. он свободен только сегодня", true)]
    [InlineData("No, it is taken on Monday", true)]
    [InlineData("Dell P2423D (EQ-MON-007) у него же не такие даты", true)]
    [InlineData("Which dates is it free on?", false)]
    [InlineData("это не так, проверь", true)]
    [InlineData("Нужен ноутбук на неделю", false)]
    [InlineData("I need a camera tomorrow", false)]
    public void Disputes_of_the_employee_are_recognised(string question, bool dispute)
    {
        (AssistantAnswerVerifier.IsDispute(question)).ShouldBe(dispute);
    }

    public static TheoryData<string, string> DateClaims => new()
    {
        { "- Blue Yeti (EQ-MIC-009) - свободен с 2026-12-05, можно взять на 7 дней.", "2026-12-05..2026-12-11" },
        { "- Canon EOS R50 (EQ-CAM-013) - free from 2026-12-07 to 2026-12-13", "2026-12-07..2026-12-13" },
        { "- Dell P2423D (EQ-MON-001) - свободен 2026-12-07 по 2026-12-09", "2026-12-07..2026-12-09" },
        { "- Lenovo (EQ-LAP-010) - free 2026-12-14 - 2026-12-16 (3 days)", "2026-12-14..2026-12-16" },
        { "- Blue Yeti (EQ-MIC-006) - свободен с 2026-12-06, самая длинная серия 2027-01-01 - 2027-04-03 (93 дня)", "2027-01-01..2027-04-03;2026-12-06..2026-12-06" },
        { "- Blue Yeti (EQ-MIC-009) - свободен сегодня, можно взять на 3 дня", "2026-12-05..2026-12-07" },
        { "- Blue Yeti (EQ-MIC-009) - свободен сегодня", "2026-12-05..2026-12-05" },
        { "- Jabra (EQ-HEA-001) - свободен с 2026-12-02, максимальный срок 14 дней", "2026-12-02..2026-12-02" },
        { "- Blue Yeti (EQ-MIC-003) - занят до 2026-12-13", "" },
        { "- Dell P2423D (EQ-MON-007) - not free from 2026-12-07 to 2026-12-09", "" },
        { "- Dell P2423D (EQ-MON-007) - a good monitor for a second screen", "" },
        { "- Dell P2423D (EQ-MON-007) - free from 2026-12-05 to 2028-12-05", "" },
        { "- **Apple MacBook Air 13 M2 (EQ-LAP-004)** - free from 12 Jan 2027 onward, lightweight and long-battery-life, ideal for travel.", "2027-01-12..2027-01-12" },
        { "- Lenovo ThinkPad T14 Gen 4 (EQ-LAP-006) - free 11-15 Jan, within the 14-day loan limit, has HDMI", "2027-01-11..2027-01-15" },
        { "- **Canon EOS R50 (EQ-CAM-013)** - свободна 7 декабря, 4K, беспроводная связь", "2026-12-07..2026-12-07" },
        { "- Canon EOS R50 (EQ-CAM-013) - free on 2026-12-08 & 09, 4K video, wireless, zoom lens.", "2026-12-08..2026-12-09" },
        { "- Nikon Z50 (EQ-CAM-008) - free from January 4 to 6, 2027", "2027-01-04..2027-01-06" },
        { "- Nikon Z50 (EQ-CAM-008) - свободна с 11 по 15 января", "2027-01-11..2027-01-15" },
        { "- Nikon Z50 (EQ-CAM-008) - free on 3 December 2027 for 2 days", "2027-12-03..2027-12-04" },
        { "- Nikon Z50 (EQ-CAM-008) - free on 4 December", "2027-12-04..2027-12-04" },
        { "- **Blue Yeti (EQ-MIC-006)** - free 2026-12-13 to 2026-12-15 and 2026-12-19 to 2026-12-21; not free on Friday 2026-12-18.", "2026-12-13..2026-12-15;2026-12-19..2026-12-21" },
        { "- Optoma HD29i (EQ-PRO-009) - first free on 2026-12-15, but taken on 2026-12-18", "2026-12-15..2026-12-15" },
    };

    [Theory]
    [InlineData("- **Blue Yeti (EQ-MIC-006)** - free 2026-12-13 to 2026-12-15 and 2026-12-19 to 2026-12-21; not free on Friday 2026-12-18.", "2026-12-18..2026-12-18")]
    [InlineData("- Dell P2423D (EQ-MON-007) - not free from 2026-12-07 to 2026-12-09", "2026-12-07..2026-12-09")]
    [InlineData("- Blue Yeti (EQ-MIC-003) - занят 7 декабря, свободен с 2026-12-08", "2026-12-07..2026-12-07")]
    [InlineData("- Dell P2423D (EQ-MON-001) - free from 2026-12-07 to 2026-12-09", "")]
    public void Taken_claims_of_a_line_are_read_clause_by_clause(string line, string expected)
    {
        var ranges = AssistantAnswerVerifier.ClaimedTakenRanges(line, new DateOnly(2026, 12, 5));

        string.Join(";", ranges.Select(range => $"{range.From:yyyy-MM-dd}..{range.To:yyyy-MM-dd}")).ShouldBe(expected);
    }

    [Fact]
    public void Dates_in_words_become_iso_dates_with_the_next_year_when_the_day_has_passed()
    {
        var today = new DateOnly(2026, 12, 5);

        AssistantAnswerVerifier.NormaliseDates("12 - 25 January 2027 or Dec 20th", today).ShouldBe("2027-01-12 - 2027-01-25 or 2026-12-20");
        AssistantAnswerVerifier.NormaliseDates("from 30 February, May I ask, in 14-day blocks", today).ShouldBe("from 30 February, May I ask, in 14-day blocks");
    }

    private static readonly (string Name, int MaxLoanDays)[] Categories =
    [
        ("Cameras", 7), ("Laptops", 14), ("Monitors", 30), ("Projectors", 5), ("Drones", 3), ("Audio recorders", 7),
    ];

    [Fact]
    public void A_wrong_longest_loan_of_a_category_is_flagged_with_the_line_and_the_correct_limits()
    {
        const string Line = "If you need a longer loan, consider a different category (e.g., Monitors or Projectors) that allows up to 30 days.";
        var reply = $"No cameras are available for the entire 7-28 December period.\nThe longest loan for the Cameras category is 7 days.\n{Line}";

        var issues = AssistantAnswerVerifier.LoanLimitIssues("I want to borrow a camera from 7 to 28 December", reply, Categories);

        var issue = issues.ShouldHaveSingleItem();
        issue.Kind.ShouldBe(AnswerIssueKinds.WrongLoanLimit);
        issue.Instruction.ShouldBe("The longest loan of Projectors is 5 days, not 30. State longest loans exactly as list_categories gives them.");
        issue.Line.ShouldBe(Line);
        issue.Replacement.ShouldBe("Longest loan in days: Monitors 30, Projectors 5.");
        AssistantAnswerVerifier.ReplaceWrongLoanLimitLines(reply, issues).ShouldEndWith("\nLongest loan in days: Monitors 30, Projectors 5.");
    }

    [Theory]
    [InlineData("- Cameras - up to **7 days**\n- Drones - up to **3 days** (specialised)\n- Monitors - up to **30 days**")]
    [InlineData("The laptop category allows a maximum loan of 14 days, but the period covers 15 days.")]
    [InlineData("- Lenovo ThinkPad T14 Gen 4 (EQ-LAP-006) - free 11-15 Jan, within the 14-day laptop loan limit.")]
    [InlineData("This camera is free for up to 3 days from 2026-12-08.")]
    [InlineData("You can take it for up to 20 days.")]
    public void Correct_longest_loans_and_free_runs_are_not_flagged(string reply)
    {
        AssistantAnswerVerifier.LoanLimitIssues("question", reply, Categories).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Laptops can be borrowed for up to 7 days.", "Laptops", 14)]
    [InlineData("- Drones - up to **5 days**", "Drones", 3)]
    [InlineData("Cameras allow up to 14 days, laptops up to 14 days.", "Cameras", 7)]
    [InlineData("Cameras (камеры): не более 10 дней.", "Cameras", 7)]
    public void Wrong_longest_loans_are_flagged(string reply, string category, int limit)
    {
        var issue = AssistantAnswerVerifier.LoanLimitIssues("question", reply, Categories).ShouldHaveSingleItem();

        issue.Instruction.ShouldStartWith($"The longest loan of {category} is {limit} days");
    }

    [Theory]
    [MemberData(nameof(DateClaims))]
    public void Date_claims_of_a_line_are_read_as_ranges(string line, string expected)
    {
        var ranges = AssistantAnswerVerifier.ClaimedFreeRanges(line, new DateOnly(2026, 12, 5));

        string.Join(";", ranges.Select(range => $"{range.From:yyyy-MM-dd}..{range.To:yyyy-MM-dd}")).ShouldBe(expected);
    }

    [Fact]
    public void The_correction_prompt_lists_every_problem()
    {
        var prompt = AssistantPrompts.CorrectionPrompt(["EQ-MON-001 is called \"Dell P2423D\".", "EQ-MON-007 is not free."]);

        prompt.ShouldContain("- EQ-MON-001 is called \"Dell P2423D\".");
        prompt.ShouldContain("- EQ-MON-007 is not free.");
        prompt.ShouldContain("Do not mention this check.");
    }

    private static readonly AssistantItemReference[] Laptops =
    [
        new(2, "EQ-LAP-002", "Lenovo ThinkPad T14 Gen 4", "Laptops"),
        new(5, "EQ-LAP-005", "Dell Latitude 5440", "Laptops"),
    ];

    [Theory]
    [InlineData("- No laptops are free on 2026-12-21. Consider booking on a different date.")]
    [InlineData("None of the laptops is available that day.")]
    [InlineData("К сожалению, нет свободных ноутбуков на 2026-12-21.")]
    [InlineData("Все ноутбуки заняты в этот день.")]
    public void Saying_that_nothing_is_free_when_the_search_returned_free_items_is_flagged(string reply)
    {
        var day = new DateOnly(2026, 12, 21);

        var issue = AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", reply, Laptops, Laptops, day, day, Start);

        issue.ShouldNotBeNull();
        issue.Kind.ShouldBe(AnswerIssueKinds.MissedFreeItems);
        issue.Instruction.ShouldBe("The search for 2026-12-21 to 2026-12-21 returned free items: Lenovo ThinkPad T14 Gen 4 (EQ-LAP-002), Dell Latitude 5440 (EQ-LAP-005). Do not say that nothing is free; offer these items.");
    }

    [Fact]
    public void Saying_that_nothing_is_free_without_a_search_for_the_asked_dates_is_flagged()
    {
        var issue = AssistantAnswerVerifier.NothingFreeIssue("Need a laptop from today for 3 days", "No laptops are available.", Laptops, [], null, null, Start);

        issue.ShouldNotBeNull();
        issue.Kind.ShouldBe(AnswerIssueKinds.RangeNotSearched);
        issue.Instruction.ShouldContain("availableFrom 2026-12-01 and availableTo 2026-12-03");
    }

    [Fact]
    public void A_search_for_other_dates_does_not_prove_that_the_asked_dates_are_taken()
    {
        var other = new DateOnly(2026, 12, 22);

        var issue = AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", "No laptops are free on that day.", Laptops, [], other, other, Start);

        issue.ShouldNotBeNull().Kind.ShouldBe(AnswerIssueKinds.RangeNotSearched);
    }

    [Fact]
    public void A_true_answer_that_nothing_is_free_is_not_flagged()
    {
        var day = new DateOnly(2026, 12, 21);

        AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", "No laptops are free on 2026-12-21.", Laptops, [], day, day, Start).ShouldBeNull();
    }

    [Fact]
    public void Nothing_is_compared_when_no_tool_returned_any_item()
    {
        AssistantAnswerVerifier.NothingFreeIssue("I need a 3D printer on 2026-12-21", "The catalogue has no 3D printer, none is available.", [], [], null, null, Start).ShouldBeNull();
    }

    [Fact]
    public void An_answer_that_names_items_is_left_to_the_other_checks()
    {
        var day = new DateOnly(2026, 12, 21);

        AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", "Dell Latitude 5440 (EQ-LAP-005) is free; the others are taken.", Laptops, Laptops, day, day, Start).ShouldBeNull();
    }

    [Fact]
    public void Saying_that_nothing_is_free_next_to_items_called_taken_is_flagged()
    {
        var day = new DateOnly(2026, 12, 18);
        var microphone = new AssistantItemReference(9, "EQ-MIC-009", "Blue Yeti", "Microphones");
        const string Reply = "- **Blue Yeti (EQ-MIC-009)** - free 2026-12-14 to 2026-12-17; not free on Friday 2026-12-18.\n- No microphone in the catalogue is free on Friday 2026-12-18.";

        var issue = AssistantAnswerVerifier.NothingFreeIssue("And a microphone for the same day?", Reply, [microphone], [microphone], day, day, Start);

        issue.ShouldNotBeNull().Kind.ShouldBe(AnswerIssueKinds.MissedFreeItems);
    }

    [Fact]
    public void An_answer_that_offers_a_free_item_and_calls_the_others_taken_is_not_flagged()
    {
        var day = new DateOnly(2026, 12, 21);

        AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", "- Dell Latitude 5440 (EQ-LAP-005) - free on 2026-12-21.\n- The other laptops are taken on that day.", Laptops, Laptops, day, day, Start).ShouldBeNull();
    }

    [Fact]
    public void A_positive_answer_without_item_names_is_not_flagged()
    {
        var day = new DateOnly(2026, 12, 21);

        AssistantAnswerVerifier.NothingFreeIssue("I need a laptop on 2026-12-21", "Two laptops are free on that day.", Laptops, Laptops, day, day, Start).ShouldBeNull();
    }
}
