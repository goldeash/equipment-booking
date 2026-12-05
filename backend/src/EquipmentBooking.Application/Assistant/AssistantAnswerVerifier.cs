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
        CancellationToken cancellationToken)
    {
        var issues = new List<AnswerIssue>();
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
                    && !NamesOtherDates(mention.Line, from, to));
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

    /// <summary>Removes Markdown links (the chat links items itself) and bold or code marks around inventory numbers in brackets.</summary>
    public static string NormaliseMarkup(string reply)
    {
        var withoutLinks = MarkdownLinkPattern().Replace(reply, "$1");
        return WrappedNumberPattern().Replace(withoutLinks, "(${number})");
    }

    private static readonly HashSet<string> CalendarWords = new(
        ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "I", "My"],
        StringComparer.OrdinalIgnoreCase);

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
        if (written.Length == 0)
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

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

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
