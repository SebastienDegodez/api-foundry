using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The mode a team follows its divergences up with, and the APIs it overrides it for (E2.10).</summary>
public sealed record DivergenceModes
{
    public DivergenceModes(DivergenceMode team, IReadOnlyDictionary<ApiIdentity, DivergenceMode> apis)
    {
        Team = team;
        Apis = new Dictionary<ApiIdentity, DivergenceMode>(apis);
    }

    public DivergenceMode Team { get; }

    public IReadOnlyDictionary<ApiIdentity, DivergenceMode> Apis { get; }

    public static DivergenceModes Standard() => new(DivergenceMode.AlertPullRequestOnDemand, new Dictionary<ApiIdentity, DivergenceMode>());

    /// <summary>The mode of this API: its own, else the team's.</summary>
    public DivergenceMode Of(ApiIdentity api) => Apis.GetValueOrDefault(api, Team);

    public bool Equals(DivergenceModes? other) => other is not null && Team == other.Team && OrderedMaps.SameEntries(Apis, other.Apis);

    public override int GetHashCode() => HashCode.Combine(Team, OrderedMaps.EntriesHash(Apis));
}
