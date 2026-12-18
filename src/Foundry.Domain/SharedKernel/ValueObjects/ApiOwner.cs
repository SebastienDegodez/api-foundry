namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The team spaces an API belongs to (API ownership rule, §11 Isolation): the team an administrator bound the
/// repository its Microcks importer reads to. An API belongs to one team; two teams only when an administrator bound
/// the same repository to both with the same precision. An API of no repository, or of a repository bound to no team
/// space, is common: every team may change it. Every team reads every API; only a team the owner admits changes it (its
/// contract, its examples, a pull request) and sees its audit. An owner that cannot be told (an importer of a bound
/// repository lost its link to the APIs it imports) admits no team: the API is never common by default. Shared kernel.
/// </summary>
public sealed record ApiOwner
{
    /// <summary>The reason given when an unknown owner names a team.</summary>
    public const string UnknownOwnerNamesNoTeam = "unknown-owner-names-no-team";

    public ApiOwner(IEnumerable<TeamSpaceId> teams, OwnerKnowledge knowledge)
    {
        var distinct = teams.Distinct().OrderBy(team => team.Value, StringComparer.Ordinal).ToList();
        Teams = knowledge == OwnerKnowledge.Unknown && distinct.Count != 0
            ? throw new ArgumentException(UnknownOwnerNamesNoTeam, nameof(teams))
            : distinct;
        Knowledge = knowledge;
    }

    public IReadOnlyList<TeamSpaceId> Teams { get; }

    public OwnerKnowledge Knowledge { get; }

    /// <summary>No team: every team may change the API, with a warning that it is common.</summary>
    public static ApiOwner Common() => Of([]);

    /// <summary>These team spaces, none of them: common.</summary>
    public static ApiOwner Of(IEnumerable<TeamSpaceId> teams) => new(teams, OwnerKnowledge.Known);

    /// <summary>
    /// The owner of an API imported by a Microcks importer (API ownership rule, §11 Isolation): the teams its bound
    /// repositories belong to. An importer that reads no bound repository but still holds unlinked bound repositories
    /// lost its link to the API it imports: the owner is unknown, not common.
    /// </summary>
    public static ApiOwner OfImporter(IReadOnlyCollection<TeamSpaceId> boundTeams, IReadOnlyCollection<TeamSpaceId> unlinkedTeams) =>
        boundTeams.Count == 0 && unlinkedTeams.Count > 0 ? Unknown() : Of(boundTeams);

    /// <summary>An owner Foundry cannot tell: no team changes the API or sees its audit until it can.</summary>
    public static ApiOwner Unknown() => new([], OwnerKnowledge.Unknown);

    /// <summary>Whether no team owns the API, as far as Foundry knows.</summary>
    public bool IsCommon() => IsKnown() && Teams.Count == 0;

    /// <summary>Whether Foundry cannot tell who owns the API.</summary>
    public bool IsUnknown() => Knowledge == OwnerKnowledge.Unknown;

    /// <summary>
    /// Whether this team, and no other, owns the API: what an automatic merge into its repository asks (E4.3), deny by
    /// default.
    /// </summary>
    public bool IsSolely(TeamSpaceId teamSpaceId) => Teams.SequenceEqual([teamSpaceId]);

    /// <summary>Whether this team may change the API and see its audit: its own, or common; never when the owner is unknown.</summary>
    public bool Admits(TeamSpaceId teamSpaceId) => IsCommon() || (IsKnown() && Teams.Contains(teamSpaceId));

    /// <summary>The first of its teams that is among <paramref name="teams"/>; none for a common API, an unknown owner, or no team of it among them.</summary>
    public TeamSpaceId? FirstTeamAmong(IReadOnlyCollection<TeamSpaceId> teams) => Teams.FirstOrDefault(teams.Contains);

    /// <summary>
    /// Refuses a change of this API by a team it does not admit: with <see cref="ApiOwnerUnknownException"/> when the owner is
    /// unknown, with <see cref="ApiOwnedByAnotherTeamException"/> otherwise.
    /// </summary>
    public void RequireChangeBy(TeamSpaceId teamSpaceId, ApiIdentity api)
    {
        if (IsUnknown())
        {
            throw new ApiOwnerUnknownException(api);
        }
        if (!Admits(teamSpaceId))
        {
            throw new ApiOwnedByAnotherTeamException(api, this);
        }
    }

    /// <summary>
    /// Refuses, with <see cref="RepositoryOwnedByAnotherTeamException"/>, a change in this repository (a proposal of its contract,
    /// a pull request onto it) by a team it does not admit.
    /// </summary>
    public void RequireChangeBy(TeamSpaceId teamSpaceId, RepositoryName repository)
    {
        if (!Admits(teamSpaceId))
        {
            throw new RepositoryOwnedByAnotherTeamException(repository, this);
        }
    }

    public bool Equals(ApiOwner? other) => other is not null && Knowledge == other.Knowledge && Teams.SequenceEqual(other.Teams);

    public override int GetHashCode() => Teams.Aggregate(Knowledge.GetHashCode(), HashCode.Combine);

    private bool IsKnown() => Knowledge == OwnerKnowledge.Known;
}
