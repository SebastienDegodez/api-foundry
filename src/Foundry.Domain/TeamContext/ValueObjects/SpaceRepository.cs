using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// A repository and the team space an administrator of the instance attaches it to (A2.8): one repository by name, never every
/// repository of an owner, which only the settings of the instance bind.
/// </summary>
public sealed record SpaceRepository(TeamSpaceId Space, RepositoryName Repository)
{
    private const string CloneEnd = ".git";

    /// <summary>
    /// The repository as a person typed its name; refused with <see cref="RepositoryLocationInvalidException"/>. GitHub names none
    /// <c>x.git</c>: that end comes from the address it is cloned by, and is left out. Azure DevOps keeps it, a name may end so.
    /// </summary>
    public static SpaceRepository Typed(TeamSpaceId space, Forge forge, string text)
    {
        var cloned = forge == Forge.GitHub && text.EndsWith(CloneEnd, StringComparison.OrdinalIgnoreCase);
        return new SpaceRepository(space, new RepositoryName(forge, cloned ? text[..^CloneEnd.Length] : text));
    }

    /// <summary>Whether both name the same repository of the same space, whatever the case they write it in.</summary>
    internal bool IsThatOf(SpaceRepository other) => Space == other.Space && Repository.IsThatOf(other.Repository);

    /// <summary>The binding it makes, as narrow as one the settings write by name.</summary>
    internal TeamBinding Binding() => new(Space, new RepositoryScope(Repository.Forge, Repository.Value));
}
