using System.Globalization;
using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The decision journal of the team space (E1.13), and whether it allows automatic acceptance and automatic merge (E4.3):
/// the overview says « off for this space » when it does not.
/// </summary>
internal sealed record DecisionHistoryView(IReadOnlyList<DecisionHistoryView.EntryView> Entries, bool AutomaticAcceptance, bool AutomaticMerge)
{
    /// <summary>One decision of the journal; its time as Java's <c>Instant</c> writes it.</summary>
    internal sealed record EntryView(
        string ProposalId,
        string Operation,
        string ItemName,
        string Decision,
        string Reason,
        string Reviewer,
        string DecidedAt,
        DeliveryView? Delivery);

    /// <summary>The delivery that followed a decision: the examples archive and its link.</summary>
    internal sealed record DeliveryView(string ArchiveName, string Href);

    public static DecisionHistoryView Of(DecisionHistoryViewModel history, AcceptanceSetting setting) => new(
        [.. history.Entries.Select(entry => new EntryView(
            entry.ProposalId.Value,
            entry.Item.Operation.Value,
            entry.Item.ItemName.Value,
            EnumText.Lower(entry.Decision),
            entry.Reason.Text,
            entry.Reviewer.Name,
            InstantText(entry.DecidedAt),
            entry.Delivery is { } archive ? new DeliveryView(archive.Value, "/api/proposals/" + entry.ProposalId.Value + "/archive") : null))],
        setting.Allowed,
        setting.AllowsMerge());

    /// <summary>
    /// <c>Instant.toString</c>: UTC, <c>Z</c>, the seconds always, the fraction in groups of three digits only as long as it
    /// needs (<c>2026-03-14T09:30:00Z</c>, <c>2026-03-14T09:30:00.120Z</c>).
    /// </summary>
    internal static string InstantText(DateTimeOffset instant)
    {
        var utc = instant.UtcDateTime;
        var ticks = utc.Ticks % TimeSpan.TicksPerSecond;
        var fraction = ticks == 0 ? string.Empty
            : ticks % 10_000 == 0 ? (ticks / 10_000).ToString("'.'000", CultureInfo.InvariantCulture)
            : ticks % 10 == 0 ? (ticks / 10).ToString("'.'000000", CultureInfo.InvariantCulture)
            : (ticks * 100).ToString("'.'000000000", CultureInfo.InvariantCulture);
        return utc.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) + fraction + "Z";
    }
}
