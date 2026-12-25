using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Every binding of the instance (E1.1): who owns a repository. The narrowest binding wins: a team bound to the
/// repository itself owns it before a team bound to every repository of its owner; teams bound with the same precision
/// own it together.
/// </summary>
public sealed class RepositoryOwners
{
    private readonly ValueList<TeamBinding> bindings;
    private readonly ILookup<string?, TeamBinding> byName;

    public RepositoryOwners(IEnumerable<TeamBinding> bindings)
    {
        this.bindings = new ValueList<TeamBinding>(bindings);
        byName = this.bindings.ToLookup(binding => binding.Scope.Repository()?.Compared);
    }

    public static RepositoryOwners None() => new([]);

    /// <summary>The team spaces a binding names, each once.</summary>
    public IReadOnlyList<TeamSpaceId> TeamSpaces => [.. bindings.Select(binding => binding.TeamSpace).Distinct()];

    /// <summary>The repositories the bindings name: none for a binding to every repository of an owner.</summary>
    public IReadOnlyList<RepositoryName> Repositories => [.. bindings.Select(binding => binding.Scope.Repository()).OfType<RepositoryName>()];

    /// <summary>The owner of this repository: common when no binding covers it.</summary>
    public ApiOwner OwnerOf(RepositoryName repository)
    {
        var covering = byName[repository.Compared].Concat(byName[null]).Where(binding => binding.Covers(repository)).ToList();
        return ApiOwner.Of(covering.Where(binding => Narrowest(binding, covering)).Select(binding => binding.TeamSpace));
    }

    /// <summary>The same bindings with these.</summary>
    internal RepositoryOwners And(IEnumerable<TeamBinding> others) => new(bindings.Concat(others));

    /// <summary>What is bound to this team space, in the order it was bound.</summary>
    public IReadOnlyList<RepositoryScope> ScopesOf(TeamSpaceId space) => [.. bindings.Where(binding => binding.TeamSpace == space).Select(binding => binding.Scope)];

    /// <summary>Whether a binding of this team space names this very repository, not only its owner.</summary>
    internal bool Name(SpaceRepository subject) => bindings.Any(binding => binding.TeamSpace == subject.Space && binding.Names(subject.Repository));

    /// <summary>Whether a binding of any team space names this very repository.</summary>
    internal bool Name(RepositoryName repository) => bindings.Any(binding => binding.Names(repository));

    private static bool Narrowest(TeamBinding binding, List<TeamBinding> covering) =>
        !covering.Any(other => other.NarrowerThan(binding));
}
