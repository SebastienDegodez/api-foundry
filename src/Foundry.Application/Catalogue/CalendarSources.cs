using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases of the calendar read of the last pass (FR-305): the most recent comparison of the API, whose version
/// proposed is the new version and whose version in force is the old one, and the owner team of the caller, the first team
/// of the API the caller belongs to; none for a common API, one of an unknown owner, or a caller of no owner team. Takes its
/// port as an argument; reads neither Microcks nor the forge.
/// </summary>
internal static class CalendarSources
{
    internal static async Task<CalendarSource> ReadAsync(IKeptCatalogueGateway catalogue, ApiName api, IReadOnlyList<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken);
        var team = kept?.Entries.Named(api)?.Import.Owner.Teams.FirstOrDefault(teams.Contains);
        return new CalendarSource(kept, kept?.Comparisons.Of(api).FirstOrDefault(), team);
    }
}

/// <summary>The last pass kept, the most recent comparison of the API, and the owner team of the caller.</summary>
internal sealed record CalendarSource(InternalCatalogue? Kept, VersionComparison? Comparison, TeamSpaceId? Team)
{
    /// <summary>The version in force the comparison compares: the one whose end of service is announced; none without comparison.</summary>
    internal ApiVersion? OldVersion => Comparison?.Versions().Current;
}
