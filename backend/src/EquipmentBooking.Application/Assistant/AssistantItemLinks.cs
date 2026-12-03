using System.Text.RegularExpressions;
using EquipmentBooking.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// Turns the inventory numbers written in a reply into links to the items. Only numbers of existing items that
/// are not retired become links, in the order of the text, so a number invented by the model never gets a link
/// and an item named from the earlier conversation gets one even when no tool was called for it.
/// </summary>
public sealed partial class AssistantItemLinks
{
    private const int MaxCandidates = 40;

    private readonly IAppDbContext _db;

    public AssistantItemLinks(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AssistantItemReference>> FindMentionedAsync(string reply, CancellationToken cancellationToken)
    {
        var candidates = Candidates(reply);
        if (candidates.Count == 0)
        {
            return [];
        }

        var items = await _db.EquipmentItems.AsNoTracking()
            .Where(item => item.RetiredAt == null && candidates.Contains(item.InventoryNumber.ToUpper()))
            .Select(item => new AssistantItemReference(item.Id, item.InventoryNumber, item.Name, item.Category!.Name))
            .ToListAsync(cancellationToken);

        return candidates
            .Select(candidate => items.FirstOrDefault(item => item.InventoryNumber.ToUpperInvariant() == candidate))
            .OfType<AssistantItemReference>()
            .Take(AssistantTools.MaxItems)
            .ToList();
    }

    /// <summary>Words of letters and digits joined by hyphens that contain a digit, such as EQ-CAM-005, upper case and without repeats.</summary>
    internal static List<string> Candidates(string reply) =>
        InventoryNumberPattern().Matches(reply)
            .Select(match => match.Value.ToUpperInvariant())
            .Where(value => value.Any(char.IsAsciiDigit) && value.Any(char.IsAsciiLetter))
            .Distinct()
            .Take(MaxCandidates)
            .ToList();

    [GeneratedRegex(@"(?<![A-Za-z0-9-])[A-Za-z0-9]+(?:-[A-Za-z0-9]+)+(?![A-Za-z0-9-])", RegexOptions.CultureInvariant)]
    private static partial Regex InventoryNumberPattern();
}
