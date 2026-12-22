using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The APIs discovered (FR-501), by name, and the date of the last pass that read the catalogue (NFR-03); none before the first one.</summary>
public sealed record DiscoveredApisViewModel(DateTimeOffset? ReadAt, IReadOnlyList<DiscoveredApiViewModel> Apis);

/// <summary>
/// An API discovered: its name and version, its owner and its protocol, when Microcks imported it (none when it gives no
/// date), and its contract / traffic divergences; none when no traffic was observed, or for an API without owner.
/// </summary>
public sealed record DiscoveredApiViewModel(ApiIdentity Api, CataloguedApi Facts, DateTimeOffset? ImportedAt, DiscoveredDivergencesViewModel? Divergences);

/// <summary>The contract / traffic divergences of an API: a dated fact, never a verdict (NFR-02, NFR-03).</summary>
public sealed record DiscoveredDivergencesViewModel(int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt);
