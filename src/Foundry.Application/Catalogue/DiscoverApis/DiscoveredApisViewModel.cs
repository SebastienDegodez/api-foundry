using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The APIs discovered (FR-501), by name, and the date of the last pass that read the catalogue (NFR-03); none before the first one.</summary>
public sealed record DiscoveredApisViewModel(DateTimeOffset? ReadAt, IReadOnlyList<DiscoveredApiViewModel> Apis);

/// <summary>
/// An API discovered: its name and version, its owner and its protocol, when Microcks imported it (none when it gives no
/// date), its contract / traffic divergences; none when no traffic was observed, or for an API without owner; and the status of
/// its contract, none for an API without points.
/// </summary>
public sealed record DiscoveredApiViewModel(ApiIdentity Api, CataloguedApi Facts, DateTimeOffset? ImportedAt, DiscoveredDivergencesViewModel? Divergences)
{
    public DiscoveredScoreViewModel? Score { get; init; }
}

/// <summary>The status of the contract of an API for the agents and for the humans.</summary>
public sealed record DiscoveredScoreViewModel(DiscoveredStatusViewModel Agents, DiscoveredStatusViewModel Humans);

/// <summary>A status (<c>machine-readable</c>), the share of the points out of 100, and until when it is only kept since the grid changed, none otherwise.</summary>
public sealed record DiscoveredStatusViewModel(int Percent, string Status, DateTimeOffset? KeptUntil);

/// <summary>The contract / traffic divergences of an API: a dated fact, never a verdict (NFR-02, NFR-03).</summary>
public sealed record DiscoveredDivergencesViewModel(int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt);
