namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The team spaces an API belongs to (API ownership rule, §11 Isolation): the team an administrator bound the
/// repository its Microcks importer reads to. An API belongs to one team; two teams only when an administrator bound
/// the same repository to both with the same precision. An API of no repository, or of a repository bound to no team
/// space, has no owner: nobody changes it, and the company reads its name, its protocol, its version and its import date,
/// nothing else (A4.2). Every team reads the APIs of the others; only a team the owner admits changes one (its contract, its
/// examples, a pull request) and sees its audit. An owner that cannot be told (an importer of a bound repository lost its
/// link to the APIs it imports) admits no team either, and is never taken for no owner. Shared kernel.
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

    /// <summary>No team owns the API: nobody changes it until an administrator assigns it, or attaches its repository (A4.2).</summary>
    public static ApiOwner Common() => Of([]);

    /// <summary>These team spaces; none of them, no owner.</summary>
    public static ApiOwner Of(IEnumerable<TeamSpaceId> teams) => new(teams, OwnerKnowledge.Known);

    /// <summary>
    /// The owner of an API imported by a Microcks importer (API ownership rule, §11 Isolation): the teams its bound
    /// repositories belong to. An importer that reads no bound repository but still holds unlinked bound repositories
    /// lost its link to the API it imports: the owner is unknown, rather than none.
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

    /// <summary>Whether this team may change the API and see its audit: its own only, never one without owner or of an unknown owner.</summary>
    public bool Admits(TeamSpaceId teamSpaceId) => Teams.Contains(teamSpaceId);

    /// <summary>The first of its teams that is among <paramref name="teams"/>; none without owner, for an unknown owner, or no team of it among them.</summary>
    public TeamSpaceId? FirstTeamAmong(IReadOnlyCollection<TeamSpaceId> teams) => Teams.FirstOrDefault(teams.Contains);

    /// <summary>
    /// Refuses a change of this API by a team it does not admit: with <see cref="ApiOwnerUnknownException"/> when the owner is
    /// unknown, with <see cref="ApiWithoutOwnerException"/> when no team owns it, with <see cref="ApiOwnedByAnotherTeamException"/>
    /// otherwise.
    /// </summary>
    public void RequireChangeBy(TeamSpaceId teamSpaceId, ApiIdentity api)
    {
        if (IsUnknown())
        {
            throw new ApiOwnerUnknownException(api);
        }
        RequireOneOf(api.Name);
        if (!Admits(teamSpaceId))
        {
            throw new ApiOwnedByAnotherTeamException(api, this);
        }
    }

    /// <summary>
    /// Refuses, with <see cref="RepositoryOwnedByAnotherTeamException"/>, a change in this repository (a proposal of its contract,
    /// a pull request onto it) by a team it does not admit. A repository no team space holds belongs to no other team: whether this
    /// one reaches it is told by its binding, asked before.
    /// </summary>
    public void RequireChangeBy(TeamSpaceId teamSpaceId, RepositoryName repository)
    {
        if (!IsCommon() && !Admits(teamSpaceId))
        {
            throw new RepositoryOwnedByAnotherTeamException(repository, this);
        }
    }

    /// <summary>
    /// Refuses, with <see cref="ApiWithoutOwnerException"/>, an API no team owns: nothing of it but its four facts is read, and
    /// nobody changes it (A4.2). An unknown owner is not refused here: it keeps the API readable.
    /// </summary>
    public void RequireOneOf(ApiName api)
    {
        if (IsCommon())
        {
            throw new ApiWithoutOwnerException(api, Knowledge);
        }
    }

    public bool Equals(ApiOwner? other) => other is not null && Knowledge == other.Knowledge && Teams.SequenceEqual(other.Teams);

    public override int GetHashCode() => Teams.Aggregate(Knowledge.GetHashCode(), HashCode.Combine);

    private bool IsKnown() => Knowledge == OwnerKnowledge.Known;
}
