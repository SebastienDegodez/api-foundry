using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases of the calendar read of the last pass (FR-305): the most recent comparison of the API, whose version
/// proposed is the new version and whose version in force is the old one, as the caller sees it. Takes its port as an
/// argument; reads neither Microcks nor the forge.
/// </summary>
internal static class CalendarSources
{
    internal static async Task<CalendarSource> ReadAsync(IKeptCatalogueGateway catalogue, ApiName api, IReadOnlyList<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        return new CalendarSource(kept, kept?.LatestComparisonOf(api));
    }
}

/// <summary>The last pass kept and the most recent comparison of the API.</summary>
internal sealed record CalendarSource(InternalCatalogue? Kept, VersionComparison? Comparison)
{
    /// <summary>The version in force the comparison compares: the one whose end of service is announced; none without comparison.</summary>
    internal ApiVersion? OldVersion => Comparison?.Versions().Current;
}
