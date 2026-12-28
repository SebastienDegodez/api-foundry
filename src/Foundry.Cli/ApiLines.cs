using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry apis</c> as lines (FR-501), one per API:
/// <c>loyalty-points v2.0.1 · REST · loyalty-team · agents : Agent-ready, 84 % · 2 écarts contrat / trafic dont 1 cassant · vu le 2026-12-09 à 10:20 UTC</c>;
/// an API without owner with its import date, and nothing of a team nor of its divergences. The last line counts them and dates
/// the reading of the catalogue (NFR-03). Everything the catalogue holds is untrusted: <see cref="TerminalText"/>.
/// </summary>
internal sealed class ApiLines(MessageBundle messages)
{
    private const string Between = " · ";

    private static readonly HashSet<string> Known = ["human-only", "machine-readable", "agent-ready", "agent-native"];

    public IEnumerable<string> Of(ApiListReport report) =>
        report.Refusal is { } refusal ? [TerminalText.Of(refusal.Message)] : [.. report.Apis!.Select(Line), Summary(report.Apis!.Count, report.ReadAt)];

    private string Line(ListedApiReport api) => string.Join(Between,
        [TerminalText.Of(api.Name + " v" + api.Version), TerminalText.Of(api.Protocol), .. api.Owner.Teams.Count > 0 ? Owned(api) : Unowned(api)]);

    private IEnumerable<string> Owned(ListedApiReport api)
    {
        yield return TerminalText.Of(string.Join(", ", api.Owner.Teams));
        if (api.Score is { } score)
        {
            yield return Status(score.Agents);
        }
        if (api.Divergences is not { } seen)
        {
            yield return messages.Text("apis.noTraffic");
            yield break;
        }
        yield return Counted(seen);
        yield return Dated("apis.seen", seen.CheckedAt);
    }

    private IEnumerable<string> Unowned(ListedApiReport api)
    {
        yield return messages.Text(api.Owner.Kind == ApiOwnerReport.Unknown ? "apis.ownerUnknown" : "apis.unowned");
        if (api.ImportedAt is { } imported)
        {
            yield return Dated("apis.imported", imported);
        }
    }

    /// <summary>The status of the contract for the agents, « agents : Agent-ready, à confirmer, 84 % » while it is only kept since the grid changed; as the instance names it when this command does not know it.</summary>
    private string Status(DiscoveredStatusViewModel agents)
    {
        var status = Known.Contains(agents.Status) ? messages.Text("apis.score." + agents.Status) : TerminalText.Of(agents.Status);
        return messages.Text(agents.KeptUntil is null ? "apis.score" : "apis.score.toConfirm", status, agents.Percent);
    }

    private string Counted(DiscoveredDivergencesViewModel seen) =>
        messages.Text("apis.divergences", seen.Breaking + seen.NonBreaking)
        + (seen.Breaking > 0 ? " " + messages.Text("apis.breaking", seen.Breaking) : string.Empty)
        + (seen.Accepted > 0 ? messages.Text("apis.accepted", seen.Accepted) : string.Empty);

    private string Summary(int count, DateTimeOffset? readAt)
    {
        var counted = count == 0 ? messages.Text("apis.none") : messages.Text("apis.count", count);
        return counted + Between + (readAt is { } read ? Dated("apis.read", read) : messages.Text("apis.notRead"));
    }

    private string Dated(string key, DateTimeOffset at) =>
        messages.Text(key, at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), at.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture));
}
