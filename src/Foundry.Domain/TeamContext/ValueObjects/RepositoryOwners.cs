using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What the team spaces of the instance hold: every binding of a repository (E1.1), which tells who owns it, and every API
/// assigned to one of them (A4.1). The narrowest binding wins: a team bound to the
/// repository itself owns it before a team bound to every repository of its owner; teams bound with the same precision
/// own it together.
/// </summary>
public sealed class RepositoryOwners
{
    private readonly RepositoryBindings bindings;

    public RepositoryOwners(IEnumerable<TeamBinding> bindings)
        : this(new RepositoryBindings(bindings), AssignedApis.None)
    {
    }

    private RepositoryOwners(RepositoryBindings bindings, AssignedApis assigned)
    {
        this.bindings = bindings;
        Assigned = assigned;
    }

    public static RepositoryOwners None() => new([]);

    /// <summary>The APIs assigned to a team space, which tell their owner before these bindings do (<see cref="AssignedApis.OwnerOf"/>).</summary>
    public AssignedApis Assigned { get; }

    /// <summary>The team spaces a binding names, then those an API is assigned to, each once.</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces => [.. bindings.All.Select(binding => binding.TeamSpace).Union(Assigned.Spaces())];

    /// <summary>The repositories the bindings name: none for a binding to every repository of an owner.</summary>
    public IReadOnlyList<RepositoryName> Repositories => [.. bindings.All.Select(binding => binding.Scope.Repository()).OfType<RepositoryName>()];

    /// <summary>The owner of this repository: common when no binding covers it.</summary>
    public ApiOwner OwnerOf(RepositoryName repository)
    {
        var covering = bindings.Covering(repository);
        return ApiOwner.Of(covering.Where(binding => Narrowest(binding, covering)).Select(binding => binding.TeamSpace));
    }

    /// <summary>The same bindings, with the APIs assigned now.</summary>
    public RepositoryOwners Assigning(AssignedApis assigned) => new(bindings, assigned);

    /// <summary>The same bindings with these.</summary>
    internal RepositoryOwners And(IEnumerable<TeamBinding> others) => new(new RepositoryBindings(bindings.All.Concat(others)), Assigned);

    /// <summary>What is bound to this team space, in the order it was bound.</summary>
    public IReadOnlyList<RepositoryScope> ScopesOf(TeamSpaceId space) => [.. bindings.All.Where(binding => binding.TeamSpace == space).Select(binding => binding.Scope)];

    /// <summary>Whether a binding of this team space names this very repository, not only its owner.</summary>
    internal bool Name(SpaceRepository subject) => bindings.All.Any(binding => binding.TeamSpace == subject.Space && binding.Names(subject.Repository));

    /// <summary>Whether a binding of any team space names this very repository.</summary>
    internal bool Name(RepositoryName repository) => bindings.All.Any(binding => binding.Names(repository));

    private static bool Narrowest(TeamBinding binding, IReadOnlyList<TeamBinding> covering) =>
        !covering.Any(other => other.NarrowerThan(binding));
}
