using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API of the catalogue, as any internal team reads them (FR-102, NFR-02, NFR-03,
/// EP-001-S10): its breaking and non-breaking divergences, how many of them its team accepted, when they were checked (the
/// start of the last hour of counts read) and how long ago, to the whole minute; all none when no traffic was observed.
/// A dated fact, never a verdict nor a value of the traffic.
/// </summary>
public sealed record CatalogueDivergencesViewModel(int? Breaking, int? NonBreaking, int? Accepted, DateTimeOffset? CheckedAt, TimeSpan? Age)
{
    /// <summary>No traffic observed: neither counts nor date.</summary>
    public static CatalogueDivergencesViewModel NotObserved { get; } = new(null, null, null, null, null);

    /// <summary>These divergences as seen at <paramref name="now"/>.</summary>
    public static CatalogueDivergencesViewModel Of(TrafficDivergences divergences, DateTimeOffset now) => divergences.Check is { } check
        ? new(check.Counts.Breaking, check.Counts.NonBreaking, check.Counts.Accepted, check.CheckedAt, CatalogueVerification.Of(check.CheckedAt, now).Age)
        : NotObserved;
}
