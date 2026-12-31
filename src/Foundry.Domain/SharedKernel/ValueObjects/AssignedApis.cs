namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The APIs an administrator of the instance assigned to a team space (A4.1), each to one space alone, by name and so for every
/// version: what tells the owner of an API before its repositories do (API ownership rule, §11 Isolation). Every context that asks
/// who owns an API asks it here, so that the order of the two is written once, and so that a space archived owns none (A2.2). Shared kernel.
/// </summary>
public sealed class AssignedApis
{
    private readonly IReadOnlyDictionary<ApiName, TeamSpaceId> spaces;
    private readonly ArchivedSpaces archived;

    public AssignedApis(IReadOnlyDictionary<ApiName, TeamSpaceId> spaces)
        : this(spaces, ArchivedSpaces.None)
    {
    }

    /// <summary>The APIs assigned to each space, those archived included.</summary>
    public AssignedApis(IReadOnlyDictionary<ApiName, TeamSpaceId> spaces, ArchivedSpaces archived)
    {
        this.spaces = new Dictionary<ApiName, TeamSpaceId>(spaces);
        this.archived = archived;
    }

    /// <summary>No API assigned: each belongs to whom its repositories tell.</summary>
    public static AssignedApis None { get; } = new(new Dictionary<ApiName, TeamSpaceId>());

    /// <summary>The same assignments but those of the APIs of these names, which then belong to whom their repositories tell.</summary>
    public AssignedApis Without(IReadOnlySet<ApiName> names) =>
        new(spaces.Where(one => !names.Contains(one.Key)).ToDictionary(one => one.Key, one => one.Value), archived);

    /// <summary>Every team space an API is assigned to, each once.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces() => [.. spaces.Values.Distinct()];

    /// <summary>The APIs assigned to a space that is not archived, by name.</summary>
    public IReadOnlyList<ApiName> Names() => [.. spaces.Keys.Where(api => HolderOf(api) is not null).OrderBy(api => api.Value, StringComparer.Ordinal)];

    /// <summary>The APIs assigned to this space, archived or not, by name.</summary>
    public IReadOnlyList<ApiName> To(TeamSpaceId space) => [.. spaces.Where(one => one.Value == space).Select(one => one.Key).OrderBy(api => api.Value, StringComparer.Ordinal)];

    /// <summary>Whether something here tells an owner other than the repositories do: an assignment, or a space archived.</summary>
    public bool TellOwners => spaces.Count > 0 || archived.Spaces.Count > 0;

    /// <summary>The team space this API is assigned to, archived or not; none when its repositories tell its owner.</summary>
    public TeamSpaceId? SpaceOf(ApiName api) => spaces.GetValueOrDefault(api);

    /// <summary>The team space this API is assigned to; none either when that space is archived: the API then has no owner.</summary>
    public TeamSpaceId? HolderOf(ApiName api) => SpaceOf(api) is { } space && !archived.Contain(space) ? space : null;

    /// <summary>
    /// The owner of this API: the one space it is assigned to, else <paramref name="otherwise"/>, the owner its repositories tell; never a
    /// space archived. One assigned to such a space has no owner, whatever its repositories tell.
    /// </summary>
    public ApiOwner OwnerOf(ApiName api, ApiOwner otherwise) => Unarchived(SpaceOf(api) is { } space ? ApiOwner.Of([space]) : otherwise);

    /// <summary>This owner, but for the spaces archived; itself when none of them is.</summary>
    public ApiOwner Unarchived(ApiOwner owner) => owner.Teams.Any(archived.Contain) ? ApiOwner.Of(owner.Teams.Where(team => !archived.Contain(team))) : owner;

    /// <summary>Whether no assignment takes this API from the team space: the owner its repositories tell, if any, is then to be asked.</summary>
    public bool LeaveTo(TeamSpaceId space, ApiName api) => (SpaceOf(api) ?? space) == space;

    /// <summary>Refuses, with <see cref="ApiOwnedByAnotherTeamException"/>, an API assigned to another space than this one.</summary>
    public void RequireLeftTo(TeamSpaceId space, ApiIdentity api) => OwnerOf(api.Name, ApiOwner.Of([space])).RequireChangeBy(space, api);
}
