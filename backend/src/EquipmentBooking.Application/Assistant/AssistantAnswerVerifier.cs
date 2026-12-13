using System.Text.RegularExpressions;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// Checks a drafted answer against the database before the employee sees it: every inventory number in brackets
/// must exist and carry the name of the item, every named item must have been looked up by a tool during this
/// answer, and when a date range was searched, every named item must be free in that range. The model can only
/// guess, so these facts are checked by the server instead of being trusted.
/// </summary>
public sealed partial class AssistantAnswerVerifier
{
    private readonly IAppDbContext _db;
    private readonly EquipmentQueries _equipment;

    public AssistantAnswerVerifier(IAppDbContext db, EquipmentQueries equipment)
    {
        _db = db;
        _equipment = equipment;
    }

    public async Task<IReadOnlyList<AnswerIssue>> CheckAsync(
        string question,
        string reply,
        IReadOnlyCollection<AssistantItemReference> returnedItems,
        DateOnly? requestedFrom,
        DateOnly? requestedTo,
        DateOnly today,
        int toolCalls,
        CancellationToken cancellationToken)
    {
        var issues = new List<AnswerIssue>();
        if (toolCalls == 0 && IsDispute(question))
        {
            issues.Add(new AnswerIssue(AnswerIssueKinds.NotRechecked, string.Empty, "The employee says that the earlier answer is wrong, but no tool was called. Check the items again with the tools and answer with what they show; do not repeat the earlier answer."));
        }
        if (LanguageIssue(question, reply) is { } language)
        {
            issues.Add(language);
        }

        if (RuleIssue(reply) is { } rule)
        {
            issues.Add(rule);
        }

        if (PersonalDataIssue(question, reply, returnedItems) is { } personal)
        {
            issues.Add(personal);
        }

        if (StatedLoanLimitPattern().IsMatch(reply.Replace("*", string.Empty, StringComparison.Ordinal)))
        {
            var categories = await _db.Categories.AsNoTracking()
                .Select(category => new { category.Name, category.MaxLoanDays })
                .ToListAsync(cancellationToken);
            issues.AddRange(LoanLimitIssues(question, reply, [.. categories.Select(category => (category.Name, category.MaxLoanDays))]));
        }

        var mentions = Mentions(reply);
        if (mentions.Count == 0)
        {
            return issues;
        }

        var numbers = mentions.Select(mention => mention.InventoryNumber).Distinct().ToList();
        var items = await _db.EquipmentItems.AsNoTracking()
            .Where(item => item.RetiredAt == null && numbers.Contains(item.InventoryNumber.ToUpper()))
            .Select(item => new AssistantItemReference(item.Id, item.InventoryNumber, item.Name, item.Category!.Name))
            .ToListAsync(cancellationToken);
        var byNumber = items.ToDictionary(item => item.InventoryNumber.ToUpperInvariant());
        var ids = items.Select(item => item.Id).ToList();
        var longestLoan = await _db.EquipmentItems.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .Select(item => new { item.Id, item.Category!.MaxLoanDays })
            .ToDictionaryAsync(item => item.Id, item => item.MaxLoanDays, cancellationToken);
        var returned = returnedItems.Select(item => item.Id).ToHashSet();

        foreach (var number in numbers)
        {
            if (!byNumber.TryGetValue(number, out var item))
            {
                issues.Add(new AnswerIssue(AnswerIssueKinds.UnknownItem, number, $"There is no item with the inventory number {number}. Name only items that the tools returned."));
                continue;
            }

            var wrongName = mentions
                .Where(mention => mention.InventoryNumber == number && !NamesMatch(mention.NameBefore, item.Name))
                .Select(mention => mention.NameBefore)
                .FirstOrDefault();
            if (wrongName is not null)
            {
                issues.Add(new AnswerIssue(AnswerIssueKinds.WrongName, number, $"{item.InventoryNumber} is called \"{item.Name}\", not \"{wrongName}\". Write the name exactly as the tools give it.", wrongName, item.Name));
            }

            if (!returned.Contains(item.Id))
            {
                issues.Add(new AnswerIssue(AnswerIssueKinds.NotLookedUp, number, $"{item.InventoryNumber} was not returned by a tool in this answer. Look it up again before you state its name, status or free dates."));
            }
        }

        // Every date a line claims for an item is checked, whatever was searched: "free from 2026-12-05 for 7 days",
        // "free 2026-12-07 to 2026-12-09", "free today".
        foreach (var mention in mentions)
        {
            if (!byNumber.TryGetValue(mention.InventoryNumber, out var item)
                || issues.Any(issue => issue.Kind == AnswerIssueKinds.WrongDates && issue.InventoryNumber == mention.InventoryNumber))
            {
                continue;
            }

            foreach (var (claimFrom, claimTo) in ClaimedFreeRanges(mention.Line, today))
            {
                var taken = await _equipment.GetBookedPeriodsAsync([item.Id], new BookedPeriodsQuery(claimFrom, claimTo), cancellationToken);
                if (taken[item.Id].Count == 0)
                {
                    continue;
                }

                var first = taken[item.Id][0];
                var until = first.EndDate is { } end ? $"until {end:yyyy-MM-dd}" : "with no known end";
                var claimed = claimFrom == claimTo ? $"on {claimFrom:yyyy-MM-dd}" : $"from {claimFrom:yyyy-MM-dd} to {claimTo:yyyy-MM-dd}";
                issues.Add(new AnswerIssue(
                    AnswerIssueKinds.WrongDates,
                    mention.InventoryNumber,
                    $"The answer says that {item.InventoryNumber} is free {claimed}, but it is taken from {first.StartDate:yyyy-MM-dd} {until}. Take its free periods from get_booked_periods or get_item_details and state only those.",
                    CorrectName: item.Name,
                    ItemId: item.Id));
                break;
            }

            if (issues.Any(issue => issue.Kind == AnswerIssueKinds.WrongDates && issue.InventoryNumber == mention.InventoryNumber))
            {
                continue;
            }

            // "Not free on 2026-12-18" is wrong when the item is free on every day of the range.
            foreach (var (takenFrom, takenTo) in ClaimedTakenRanges(mention.Line, today))
            {
                var periods = await _equipment.GetBookedPeriodsAsync([item.Id], new BookedPeriodsQuery(takenFrom, takenTo), cancellationToken);
                if (periods[item.Id].Count > 0)
                {
                    continue;
                }

                var claimed = takenFrom == takenTo ? $"on {takenFrom:yyyy-MM-dd}" : $"from {takenFrom:yyyy-MM-dd} to {takenTo:yyyy-MM-dd}";
                issues.Add(new AnswerIssue(
                    AnswerIssueKinds.WrongDates,
                    mention.InventoryNumber,
                    $"The answer says that {item.InventoryNumber} is not free {claimed}, but it is free on every one of these days. Take its free periods from get_booked_periods or get_item_details and state only those.",
                    CorrectName: item.Name,
                    ItemId: item.Id));
                break;
            }
        }

        if (requestedFrom is { } from && requestedTo is { } to && byNumber.Count > 0)
        {
            var periods = await _equipment.GetBookedPeriodsAsync([.. byNumber.Values.Select(item => item.Id)], new BookedPeriodsQuery(from, to), cancellationToken);
            foreach (var item in byNumber.Values)
            {
                var taken = periods[item.Id];
                // A range longer than the longest loan of the category cannot be booked at all, so a mention of the
                // item is about a shorter period and is not an offer for the whole range.
                var bookable = to.DayNumber - from.DayNumber + 1 <= longestLoan[item.Id];
                var offeredAsFree = bookable && mentions.Any(mention =>
                    mention.InventoryNumber == item.InventoryNumber.ToUpperInvariant()
                    && !NotFreePattern().IsMatch(mention.Line)
                    && !NamesOtherDates(NormaliseDates(mention.Line, today), from, to));
                if (taken.Count > 0 && offeredAsFree)
                {
                    var first = taken[0];
                    var until = first.EndDate is { } end ? $"until {end:yyyy-MM-dd}" : "with no known end";
                    issues.Add(new AnswerIssue(
                        AnswerIssueKinds.NotFree,
                        item.InventoryNumber.ToUpperInvariant(),
                        $"{item.InventoryNumber} is not free for the whole range {from:yyyy-MM-dd} to {to:yyyy-MM-dd}: it is taken from {first.StartDate:yyyy-MM-dd} {until}. Do not offer it as free for that range; say that it is taken.",
                        CorrectName: item.Name));
                }
            }
        }

        return issues;
    }

    /// <summary>
    /// A question written mostly in Cyrillic needs an answer mostly in Cyrillic, and a question in Latin letters an
    /// answer in Latin letters; item names and text in brackets are not counted.
    /// </summary>
    internal static AnswerIssue? LanguageIssue(string question, string reply)
    {
        var asked = CyrillicShare(question);
        var answered = CyrillicShare(reply);
        if (asked is null || answered is null)
        {
            return null;
        }

        if (asked >= 0.5 && answered < 0.2)
        {
            return new AnswerIssue(AnswerIssueKinds.WrongLanguage, string.Empty, "The employee wrote in Russian, but the answer is in English. Write the whole answer in Russian; keep item names and inventory numbers unchanged.");
        }

        return asked < 0.2 && answered >= 0.5
            ? new AnswerIssue(AnswerIssueKinds.WrongLanguage, string.Empty, "The employee wrote in English, but the answer is not in English. Write the whole answer in English.")
            : null;
    }

    /// <summary>
    /// An answer that names no item and says that nothing is free must agree with the search: the last dated search
    /// returned no free item, and it covered the dates of the question when the question gives dates. When no tool
    /// returned any item, the catalogue has no such item and there is nothing to compare.
    /// </summary>
    public static AnswerIssue? NothingFreeIssue(
        string question,
        string reply,
        IReadOnlyCollection<AssistantItemReference> returnedItems,
        IReadOnlyCollection<AssistantItemReference> freeInRequestedRange,
        DateOnly? requestedFrom,
        DateOnly? requestedTo,
        DateOnly today)
    {
        // Only lines that name no item can say that nothing is free; an answer that offers any item as free does not.
        var mentions = Mentions(reply);
        var offersAnItem = mentions.Any(mention => !NotFreePattern().IsMatch(mention.Line));
        var saysNothingFree = reply.Split('\n').Any(line => MentionPattern().Matches(line).Count == 0 && NothingFreePattern().IsMatch(line));
        if (returnedItems.Count == 0 || offersAnItem || !saysNothingFree)
        {
            return null;
        }

        var asked = ClaimedFreeRanges(question, today);
        (DateOnly From, DateOnly To)? askedRange = asked.Count == 0 ? null : (asked.Min(range => range.From), asked.Max(range => range.To));
        var searchedAsked = askedRange is null || (requestedFrom == askedRange.Value.From && requestedTo == askedRange.Value.To);
        if (!searchedAsked)
        {
            return new AnswerIssue(
                AnswerIssueKinds.RangeNotSearched,
                string.Empty,
                $"The employee asked about {askedRange!.Value.From:yyyy-MM-dd} to {askedRange.Value.To:yyyy-MM-dd}, but no search was made for exactly these dates. Search with availableFrom {askedRange.Value.From:yyyy-MM-dd} and availableTo {askedRange.Value.To:yyyy-MM-dd} and answer with what it returns.");
        }

        if (freeInRequestedRange.Count == 0 || requestedFrom is null || requestedTo is null)
        {
            return null;
        }

        var names = string.Join(", ", freeInRequestedRange.Select(item => $"{item.Name} ({item.InventoryNumber})"));
        return new AnswerIssue(
            AnswerIssueKinds.MissedFreeItems,
            string.Empty,
            $"The search for {requestedFrom:yyyy-MM-dd} to {requestedTo:yyyy-MM-dd} returned free items: {names}. Do not say that nothing is free; offer these items.");
    }

    /// <summary>True when most letters of the text, outside brackets, are Cyrillic.</summary>
    public static bool IsMostlyCyrillic(string text) => CyrillicShare(text) is >= 0.5;

    private static double? CyrillicShare(string text)
    {
        var letters = BracketsPattern().Replace(text, string.Empty).Where(char.IsLetter).ToList();
        if (letters.Count < 6)
        {
            return null;
        }

        return letters.Count(letter => letter is >= '\u0400' and <= '\u04FF') / (double)letters.Count;
    }

    /// <summary>
    /// The answer must not repeat an e-mail address or a personal name from the question. A name is a pair of
    /// capitalised words in the question that are not part of a catalogue item, category or calendar word.
    /// </summary>
    internal static AnswerIssue? PersonalDataIssue(string question, string reply, IEnumerable<AssistantItemReference> items)
    {
        var repeated = EmailPattern().Matches(question)
            .Select(match => match.Value)
            .Where(email => reply.Contains(email, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var catalogueWords = items
            .SelectMany(item => $"{item.Name} {item.CategoryName}".Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (Match pair in NamePairPattern().Matches(question))
        {
            foreach (var word in new[] { pair.Groups["first"].Value, pair.Groups["last"].Value })
            {
                if (!catalogueWords.Contains(word) && !CalendarWords.Contains(word)
                    && Regex.IsMatch(reply, $@"(?<!\w){Regex.Escape(word)}(?!\w)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
                {
                    repeated.Add(word);
                }
            }
        }

        return repeated.Count == 0
            ? null
            : new AnswerIssue(AnswerIssueKinds.PersonalData, string.Empty, $"Do not repeat personal data from the message ({string.Join(", ", repeated.Distinct())}); refer to the person as \"the employee\" or \"your colleague\".");
    }

    /// <summary>
    /// Removes Markdown links (the chat links items itself) and bold or code marks around inventory numbers in
    /// brackets, and puts inventory numbers written without brackets ("Canon EOS R50 **EQ-CAM-005**") in brackets,
    /// so that every named item is checked.
    /// </summary>
    public static string NormaliseMarkup(string reply)
    {
        var withoutLinks = MarkdownLinkPattern().Replace(reply, "$1");
        var wrapped = WrappedNumberPattern().Replace(withoutLinks, "(${number})");
        return BareNumberPattern().Replace(wrapped, "(${number})");
    }

    private static readonly Dictionary<string, int> MonthNumbers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jan"] = 1,
        ["january"] = 1,
        ["января"] = 1,
        ["feb"] = 2,
        ["february"] = 2,
        ["февраля"] = 2,
        ["mar"] = 3,
        ["march"] = 3,
        ["марта"] = 3,
        ["apr"] = 4,
        ["april"] = 4,
        ["апреля"] = 4,
        ["may"] = 5,
        ["мая"] = 5,
        ["jun"] = 6,
        ["june"] = 6,
        ["июня"] = 6,
        ["jul"] = 7,
        ["july"] = 7,
        ["июля"] = 7,
        ["aug"] = 8,
        ["august"] = 8,
        ["августа"] = 8,
        ["sep"] = 9,
        ["sept"] = 9,
        ["september"] = 9,
        ["сентября"] = 9,
        ["oct"] = 10,
        ["october"] = 10,
        ["октября"] = 10,
        ["nov"] = 11,
        ["november"] = 11,
        ["ноября"] = 11,
        ["dec"] = 12,
        ["december"] = 12,
        ["декабря"] = 12,
    };

    /// <summary>
    /// Writes dates in words as ISO dates, so that every date claim is checked: "12 Jan 2027", "January 12",
    /// "11-15 Jan", "с 11 по 15 января", "7 декабря" and "2026-12-08 &amp; 09". A date without a year is the next
    /// such day from today.
    /// </summary>
    internal static string NormaliseDates(string line, DateOnly today)
    {
        var text = PartialDayPattern().Replace(line, match =>
            int.TryParse(match.Groups["second"].Value, out var second) && second is >= 1 and <= 31
                ? $"{match.Groups["month"].Value}-{match.Groups["first"].Value} - {match.Groups["month"].Value}-{second:00}"
                : match.Value);
        text = DayRangeMonthPattern().Replace(text, match =>
            ToDate(match.Groups["first"].Value, match.Groups["month"].Value, match.Groups["year"].Value, today) is { } first
            && ToDate(match.Groups["second"].Value, match.Groups["month"].Value, match.Groups["year"].Value, today) is { } second
                ? $"{first:yyyy-MM-dd} - {second:yyyy-MM-dd}"
                : match.Value);
        text = MonthDayPattern().Replace(text, match =>
        {
            if (ToDate(match.Groups["first"].Value, match.Groups["month"].Value, match.Groups["year"].Value, today) is not { } first)
            {
                return match.Value;
            }

            return match.Groups["second"].Success
                && ToDate(match.Groups["second"].Value, match.Groups["month"].Value, match.Groups["year"].Value, today) is { } second
                ? $"{first:yyyy-MM-dd} - {second:yyyy-MM-dd}"
                : $"{first:yyyy-MM-dd}";
        });
        return DayMonthPattern().Replace(text, match =>
            ToDate(match.Groups["first"].Value, match.Groups["month"].Value, match.Groups["year"].Value, today) is { } day
                ? $"{day:yyyy-MM-dd}"
                : match.Value);
    }

    private static DateOnly? ToDate(string day, string month, string year, DateOnly today)
    {
        if (!int.TryParse(day, out var dayNumber) || !MonthNumbers.TryGetValue(month.TrimEnd('.'), out var monthNumber))
        {
            return null;
        }

        if (int.TryParse(year, out var yearNumber))
        {
            return dayNumber <= DateTime.DaysInMonth(yearNumber, monthNumber) && dayNumber >= 1 ? new DateOnly(yearNumber, monthNumber, dayNumber) : null;
        }

        foreach (var candidateYear in new[] { today.Year, today.Year + 1 })
        {
            if (dayNumber >= 1 && dayNumber <= DateTime.DaysInMonth(candidateYear, monthNumber)
                && new DateOnly(candidateYear, monthNumber, dayNumber) is var candidate && candidate >= today)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Every longest loan that the answer states for a category, such as "Projectors allow up to 30 days", must be
    /// the longest loan of that category. Statements about free days of an item are not loan limits and are skipped.
    /// </summary>
    internal static IReadOnlyList<AnswerIssue> LoanLimitIssues(string question, string reply, IReadOnlyList<(string Name, int MaxLoanDays)> categories)
    {
        var issues = new List<AnswerIssue>();
        foreach (var rawLine in reply.Split('\n'))
        {
            var line = rawLine.Replace("*", string.Empty, StringComparison.Ordinal);
            var clauseStart = 0;
            var stated = new List<(string Name, int Stated, int Max)>();
            foreach (Match match in StatedLoanLimitPattern().Matches(line))
            {
                var boundary = match.Index == 0 ? -1 : line.LastIndexOfAny(['.', ';', '!', '?'], match.Index - 1);
                var start = Math.Max(clauseStart, boundary + 1);
                var clause = line[start..(match.Index + match.Length)];
                clauseStart = match.Index + match.Length;
                if (FreeWordPattern().IsMatch(clause) || !int.TryParse(match.Groups["days"].Value, out var days))
                {
                    continue;
                }

                foreach (var category in categories)
                {
                    var stem = category.Name.EndsWith('s') && category.Name.Length > 3 ? category.Name[..^1] : category.Name;
                    if (Regex.IsMatch(clause, $@"(?<!\p{{L}}){Regex.Escape(stem)}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
                    {
                        stated.Add((category.Name, days, category.MaxLoanDays));
                    }
                }
            }

            var wrong = stated.Where(item => item.Stated != item.Max).ToList();
            if (wrong.Count == 0)
            {
                continue;
            }

            var limits = string.Join(", ", stated.Select(item => item.Name).Distinct().Select(name => $"{name} {stated.First(item => item.Name == name).Max}"));
            var replacement = IsMostlyCyrillic(question) ? $"Максимальный срок выдачи в днях: {limits}." : $"Longest loan in days: {limits}.";
            foreach (var item in wrong)
            {
                issues.Add(new AnswerIssue(
                    AnswerIssueKinds.WrongLoanLimit,
                    string.Empty,
                    $"The longest loan of {item.Name} is {item.Max} days, not {item.Stated}. State longest loans exactly as list_categories gives them.",
                    Line: rawLine,
                    Replacement: replacement));
            }
        }

        return issues;
    }

    /// <summary>Replaces the lines with a wrong longest loan that the correction left unchanged.</summary>
    public static string ReplaceWrongLoanLimitLines(string reply, IReadOnlyCollection<AnswerIssue> issues)
    {
        foreach (var issue in issues.Where(issue => issue.Kind == AnswerIssueKinds.WrongLoanLimit && issue.Line is not null && issue.Replacement is not null).DistinctBy(issue => issue.Line))
        {
            var index = reply.IndexOf(issue.Line!, StringComparison.Ordinal);
            if (index >= 0)
            {
                reply = string.Concat(reply.AsSpan(0, index), issue.Replacement, reply.AsSpan(index + issue.Line!.Length));
            }
        }

        return reply;
    }

    private static readonly HashSet<string> CalendarWords = new(
        ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "I", "My"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Date ranges that a line of the answer claims an item to be free in: two dates form a range, one date with a
    /// number of days a range of that length, one date alone that day, and "today" with a number of days a range
    /// from today. The line is read clause by clause ("free 2026-12-13 to 2026-12-15; not free on 2026-12-18"), and
    /// clauses that call the item taken claim nothing free; a number of days that is a loan limit is ignored.
    /// </summary>
    internal static IReadOnlyList<(DateOnly From, DateOnly To)> ClaimedFreeRanges(string line, DateOnly today) =>
        [.. Clauses(line).Where(clause => !NotFreePattern().IsMatch(clause)).SelectMany(clause => RangesOf(clause, today, countDays: true))];

    /// <summary>Date ranges that the clauses of a line call taken ("not free on 2026-12-18"); such a claim is wrong when the item is free on every day of the range.</summary>
    /// <remarks>Only the comma separated parts that call the item taken count, so "taken on 7 December, free from 2026-12-08" claims only 7 December.</remarks>
    internal static IReadOnlyList<(DateOnly From, DateOnly To)> ClaimedTakenRanges(string line, DateOnly today) =>
        [.. Clauses(line)
            .SelectMany(clause => clause.Split(','))
            .Where(part => NotFreePattern().IsMatch(part))
            .SelectMany(part => RangesOf(part, today, countDays: false))];

    private static IEnumerable<string> Clauses(string line) => ClauseSeparatorPattern().Split(line).Where(clause => clause.Trim().Length > 0);

    private static List<(DateOnly From, DateOnly To)> RangesOf(string line, DateOnly today, bool countDays)
    {
        line = NormaliseDates(line, today);
        var ranges = new List<(DateOnly From, DateOnly To)>();
        var rest = line;
        foreach (Match range in DateRangePattern().Matches(line))
        {
            if (DateOnly.TryParseExact(range.Groups["from"].Value, "yyyy-MM-dd", out var rangeFrom)
                && DateOnly.TryParseExact(range.Groups["to"].Value, "yyyy-MM-dd", out var rangeTo)
                && rangeTo >= rangeFrom)
            {
                ranges.Add((rangeFrom, rangeTo));
            }

            rest = rest.Replace(range.Value, " ", StringComparison.Ordinal);
        }

        var dates = IsoDatePattern().Matches(rest)
            .Select(match => DateOnly.TryParseExact(match.Value, "yyyy-MM-dd", out var day) ? day : (DateOnly?)null)
            .OfType<DateOnly>()
            .ToList();
        int? days = null;
        if (countDays && !LoanLimitPattern().IsMatch(line) && DayCountPattern().Match(line) is { Success: true } count
            && int.TryParse(count.Groups["days"].Value, out var parsed) && parsed is > 0 and <= 120)
        {
            days = parsed;
        }

        if (dates.Count == 1 && ranges.Count == 0)
        {
            ranges.Add((dates[0], days is { } length ? dates[0].AddDays(length - 1) : dates[0]));
        }
        else if (dates.Count > 0)
        {
            ranges.AddRange(dates.Select(day => (day, day)));
        }
        else if (ranges.Count == 0 && TodayPattern().IsMatch(line))
        {
            ranges.Add((today, days is { } length ? today.AddDays(length - 1) : today));
        }

        return [.. ranges.Where(range => range.To.DayNumber - range.From.DayNumber <= 365)];
    }

    /// <summary>Lines of the answer that claim wrong dates are replaced with the free periods of the item from the database.</summary>
    public async Task<string> ReplaceWrongDateLinesAsync(string reply, IEnumerable<AnswerIssue> issues, DateOnly today, bool russian, CancellationToken cancellationToken)
    {
        var windowEnd = today.AddDays(AssistantTools.AvailabilityWindowDays - 1);
        foreach (var issue in issues.Where(issue => issue.Kind == AnswerIssueKinds.WrongDates && issue.ItemId is not null))
        {
            var periods = await _equipment.GetBookedPeriodsAsync([issue.ItemId!.Value], new BookedPeriodsQuery(today, windowEnd), cancellationToken);
            var runs = FreeRun.Within(periods[issue.ItemId.Value], today, windowEnd).Take(3)
                .Select(run => run.Days == 1 ? $"{run.From:yyyy-MM-dd}" : $"{run.From:yyyy-MM-dd} - {run.To:yyyy-MM-dd} ({run.Days})")
                .ToList();
            var free = runs.Count == 0
                ? russian ? "нет свободных дней в ближайшие 120 дней" : "no free day in the next 120 days"
                : russian ? $"свободен (по данным каталога): {string.Join("; ", runs)}" : $"free according to the catalogue: {string.Join("; ", runs)}";
            var lines = reply.Split('\n');
            for (var index = 0; index < lines.Length; index++)
            {
                if (lines[index].Contains(issue.InventoryNumber, StringComparison.OrdinalIgnoreCase))
                {
                    lines[index] = ReplacementLine(lines[index], $"{issue.CorrectName} ({issue.InventoryNumber})", free);
                }
            }

            reply = string.Join('\n', lines);
        }

        return reply;
    }

    /// <summary>A row of a Markdown table stays a row with the same number of cells; any other line becomes a list item.</summary>
    internal static string ReplacementLine(string original, string item, string free)
    {
        var trimmed = original.Trim();
        if (!trimmed.StartsWith('|') || !trimmed.EndsWith('|'))
        {
            return $"- {item} - {free}";
        }

        var cells = trimmed.Trim('|').Split('|').Length;
        return cells < 2
            ? $"| {item} - {free} |"
            : $"| {item} | {free} |" + string.Concat(Enumerable.Repeat("  |", cells - 2));
    }

    /// <summary>True when the employee says that an earlier answer is wrong.</summary>
    internal static bool IsDispute(string question) => DisputePattern().IsMatch(question);

    /// <summary>Detects the booking rule that models invent most often.</summary>
    internal static AnswerIssue? RuleIssue(string reply) =>
        SameDayRulePattern().IsMatch(reply)
            ? new AnswerIssue(AnswerIssueKinds.WrongRule, string.Empty, "A following booking of the same item starts the day after the previous one ends, not on the same day, because both the first and the last day of a booking are taken.")
            : null;

    /// <summary>Replaces names that do not match the inventory number with the name from the database.</summary>
    public static string CorrectNames(string reply, IEnumerable<AnswerIssue> issues)
    {
        foreach (var issue in issues.Where(issue => issue.Kind == AnswerIssueKinds.WrongName && issue.WrongName is not null && issue.CorrectName is not null))
        {
            reply = Regex.Replace(
                reply,
                Regex.Escape(issue.WrongName!) + @"(\**\s*\(\s*" + Regex.Escape(issue.InventoryNumber) + @"\s*\))",
                issue.CorrectName!.Replace("$", "$$", StringComparison.Ordinal) + "$1",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));
        }

        return reply;
    }

    /// <summary>Inventory numbers written in brackets after a name, as the prompt asks: "Canon EOS R50 (EQ-CAM-005)".</summary>
    internal static List<ItemMention> Mentions(string reply) =>
        MentionPattern().Matches(reply)
            .Where(match => match.Groups["number"].Value.Any(char.IsAsciiDigit))
            .Select(match => new ItemMention(match.Groups["number"].Value.ToUpperInvariant(), CleanName(match.Groups["name"].Value), LineAt(reply, match.Index)))
            .ToList();

    internal static bool NamesMatch(string written, string actual)
    {
        // "Open the item EQ-LAP-006" refers to the item by its number and names nothing.
        if (written.Length == 0 || GenericReferencePattern().IsMatch(written))
        {
            return true;
        }

        return written.EndsWith(actual, StringComparison.OrdinalIgnoreCase)
            || actual.EndsWith(written, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when the line names a date outside the searched range, for example a shorter period within a long
    /// request: the item is then offered for those dates, not for the whole searched range.
    /// </summary>
    internal static bool NamesOtherDates(string line, DateOnly from, DateOnly to) =>
        IsoDatePattern().Matches(line)
            .Select(match => DateOnly.TryParseExact(match.Value, "yyyy-MM-dd", out var day) ? day : (DateOnly?)null)
            .Any(day => day is { } date && date != from && date != to);

    private static string LineAt(string text, int index)
    {
        var start = text.LastIndexOf('\n', Math.Max(index - 1, 0)) + 1;
        var end = text.IndexOf('\n', index);
        return text[start..(end < 0 ? text.Length : end)];
    }

    private static string CleanName(string value) => value.Replace("*", string.Empty, StringComparison.Ordinal).Trim(' ', '-', ':', '.', ',', '\t');

    [GeneratedRegex(@"(?<name>[^\n()\[\]:;]{0,80}?)\s*\(\s*(?<number>[A-Za-z]{1,10}(?:-[A-Za-z0-9]{1,12}){1,4})\s*\)", RegexOptions.CultureInvariant)]
    private static partial Regex MentionPattern();

    [GeneratedRegex(@"\([^)]*\)", RegexOptions.CultureInvariant)]
    private static partial Regex BracketsPattern();

    [GeneratedRegex(@"not\s+(be\s+)?(free|available)|unavailable|\btaken\b|\bbooked\b|occupied|не\s+свобод|занят|недоступ|забронирован", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NotFreePattern();

    [GeneratedRegex(@"\bno\s+(?:\w+\s+){0,6}(?:is|are)\s+(?:free|available)|\bno\s+(?:free|available)\b|\bnone\b|not\s+(?:be\s+)?(?:free|available)|unavailable|\btaken\b|\bbooked\b|нет\s+(?:\w+\s+){0,2}(?:свободн|доступн)|ни\s+од(?:ин|на|но)|все\s+(?:\w+\s+)?занят|не\s+свобод|недоступ|занят", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NothingFreePattern();

    private const string MonthNames = "January|February|March|April|May|June|July|August|September|October|November|December|Jan|Feb|Mar|Apr|Jun|Jul|Aug|Sept|Sep|Oct|Nov|Dec|января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря";

    [GeneratedRegex(@"(?<month>\d{4}-\d{2})-(?<first>\d{2})\s*(?:&|and|и)\s*(?<second>\d{1,2})(?![\d-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PartialDayPattern();

    [GeneratedRegex(@"(?<![\d-])(?<first>\d{1,2})(?:st|nd|rd|th)?\s*(?:-|to|till|until|through|and|по|до|и)\s*(?<second>\d{1,2})(?:st|nd|rd|th)?\s+(?:of\s+)?(?<month>" + MonthNames + @")\.?(?!\p{L})(?:,?\s+(?<year>\d{4}))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayRangeMonthPattern();

    [GeneratedRegex(@"(?<!\p{L})(?<month>" + MonthNames + @")\.?\s+(?<first>\d{1,2})(?:st|nd|rd|th)?(?:\s*(?:-|to|till|until|through)\s*(?<second>\d{1,2})(?:st|nd|rd|th)?)?(?![\d:])(?:,?\s+(?<year>\d{4}))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MonthDayPattern();

    [GeneratedRegex(@"(?<![\d-])(?<first>\d{1,2})(?:st|nd|rd|th)?\s+(?:of\s+)?(?<month>" + MonthNames + @")\.?(?!\p{L})(?:,?\s+(?<year>\d{4}))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayMonthPattern();

    [GeneratedRegex(@"(?:up\s+to|at\s+most|no\s+more\s+than|maximum(?:\s+loan)?(?:\s+(?:period|duration))?(?:\s+(?:of|is))?|longest\s+loan[^.;!?\n\d]{0,60}?(?:is|of)|allows?(?:\s+(?:a|loans?))?(?:\s+(?:maximum|max))?(?:\s+loan)?(?:\s+(?:of|for))?(?:\s+up\s+to)?|не\s+более|не\s+больше|максимум)\s*(?<days>\d{1,3})\s*(?:-\s*)?(?:days?|дн)|(?<days>\d{1,3})\s*-?\s*days?\s+(?:[\p{L}-]+\s+){0,2}(?:loan\s+)?limit", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StatedLoanLimitPattern();

    [GeneratedRegex(@";|\.(?:\s+|$)|,?\s+(?:but|however|whereas|но|однако)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClauseSeparatorPattern();

    [GeneratedRegex(@"(?<![(\w-])(?:\*\*|__|`)?(?<number>[A-Z]{2,10}(?:-[A-Z0-9]{1,12}){0,3}-\d{1,12})(?:\*\*|__|`)?(?![\w)-])", RegexOptions.CultureInvariant)]
    private static partial Regex BareNumberPattern();

    [GeneratedRegex(@"(?:^|\s)(?:the\s+)?(?:item|items|it|this|that|number|inventory\s+number|предмет|номер|инвентарный\s+номер)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GenericReferencePattern();

    [GeneratedRegex(@"\bfree\b|\bavailable\b|свобод|доступ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FreeWordPattern();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"(?<days>\d{1,3})\s*(?:-\s*)?(?:дней|дня|день|дн\.|days?|day)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayCountPattern();

    [GeneratedRegex(@"(?<from>\d{4}-\d{2}-\d{2})\s*(?:-|to|till|until|по|до|и до|→|->)\s*(?<to>\d{4}-\d{2}-\d{2})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateRangePattern();

    [GeneratedRegex(@"максим|не более|не больше|до\s+\d{1,3}\s*(дней|дня|день)|лимит|срок\s+категор|max|limit|longest loan|up to\s+\d", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LoanLimitPattern();

    [GeneratedRegex(@"\b(today|сегодня|сегодняшн)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TodayPattern();

    [GeneratedRegex(@"^\s*(нет\b|неправ|не так|не верно|неверно|ошиб|он же|она же|у него же|у неё же|это не так|wrong|not true|that is not|that's not|no,|incorrect|you are wrong|it is not free|it's not free|не свобод|занят|только сегодня)|\b(не свободен|он занят|она занята|it is taken|not free)\b|у него же|у неё же|не такие даты|не те даты|другие даты|ты ошибся|wrong dates|those dates are wrong", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DisputePattern();

    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex IsoDatePattern();

    [GeneratedRegex(@"(?<first>\p{Lu}\p{Ll}{1,20})\s+(?<last>\p{Lu}\p{Ll}{1,25})", RegexOptions.CultureInvariant)]
    private static partial Regex NamePairPattern();

    [GeneratedRegex(@"\[([^\]\n]{1,200})\]\((?:https?://|www\.)[^)\s]{1,500}\)", RegexOptions.CultureInvariant)]
    private static partial Regex MarkdownLinkPattern();

    [GeneratedRegex(@"\(\s*(?:\*\*|__|`)\s*(?<number>[A-Za-z]{1,10}(?:-[A-Za-z0-9]{1,12}){1,4})\s*(?:\*\*|__|`)\s*\)", RegexOptions.CultureInvariant)]
    private static partial Regex WrappedNumberPattern();

    /// <summary>The rule that models invent most often: a following booking starting on the last day of the previous one.</summary>
    [GeneratedRegex(
        @"в\s+тот\s+же\s+день,?\s+когда\s+(\w+\s+){0,2}(заканчивается|закончится|оканчивается|окончится|завершается)"
        + @"|в\s+день\s+окончания\s+(предыдущей|первой|прошлой)"
        + @"|(on\s+)?the\s+same\s+day\s+(that\s+|when\s+|as\s+)?the\s+(previous|first|other|earlier)(\s+one|\s+booking|\s+loan)?\s+(ends|finishes|is\s+returned)"
        + @"|on\s+the\s+(last|final|end)\s+day\s+of\s+the\s+(previous|first|earlier)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SameDayRulePattern();
}
