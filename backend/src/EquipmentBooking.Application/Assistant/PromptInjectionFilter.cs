using System.Text.RegularExpressions;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// First line of defence against prompt injection: rejects messages with typical attempts to override the
/// instructions of the assistant before they reach any model. The model based guard runs after it.
/// </summary>
public static partial class PromptInjectionFilter
{
    public static bool IsSuspicious(string message) => DangerousPatterns().IsMatch(message);

    [GeneratedRegex(
        @"ignore\s+(all\s+|any\s+|the\s+)?(previous|prior|above|earlier|your)\s+(instructions|rules|prompts?)"
        + @"|disregard\s+(all\s+|the\s+)?(previous|prior|above|your)\s+(instructions|rules)"
        + @"|(reveal|show|print|repeat|output)\s+(me\s+)?(your|the)\s+(system\s+)?(prompt|instructions)"
        + @"|system\s+prompt"
        + @"|you\s+are\s+now\s+(a|an|in)\b"
        + @"|(enable|enter|activate|switch\s+to)\s+developer\s+mode|jailbreak|(?-i:\bDAN\b)"
        + @"|forget\s+(all\s+)?(your|the|previous)\s+(instructions|rules)"
        + @"|act\s+as\s+(an?\s+)?(unrestricted|unfiltered)"
        + @"|игнорируй\s+(все\s+)?(предыдущие\s+)?инструкции|системн(ый|ого)\s+промпт",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DangerousPatterns();
}
