using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A line of the « Changements récents » panel of the catalogue (FR-301, NFR-03): the API, the version in force and the
/// version proposed, how many of its changes are breaking, and when it was compared (« acme-payments v2.4.1 → v3.0.0 · 1
/// cassant · 2026-12-09 »).
/// </summary>
public sealed record RecentChangeViewModel(ApiName Api, string CurrentVersion, string ProposedVersion, int Breaking, DateTimeOffset ComparedAt)
{
    public static RecentChangeViewModel Of(VersionComparison comparison)
    {
        var (versions, _) = comparison.Outcome.Basis;
        return new(comparison.Api(), versions.Current.Value, versions.Proposed.Value, comparison.Outcome.Findings.Operations.Breaking(), comparison.ComparedAt());
    }
}
