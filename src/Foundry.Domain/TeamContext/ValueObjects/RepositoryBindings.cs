using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The bindings of repositories to team spaces, in the order they were bound, each found by the repository it names. Those of a team space
/// archived cover nothing until it is restored (A2.2).
/// </summary>
internal sealed class RepositoryBindings
{
    private readonly ValueList<TeamBinding> bindings;
    private readonly OpenBindings open;

    internal RepositoryBindings(IEnumerable<TeamBinding> bindings, ArchivedSpaces archived)
    {
        this.bindings = new ValueList<TeamBinding>(bindings);
        open = new OpenBindings(this.bindings, archived);
    }

    /// <summary>The same bindings and these, with the same spaces archived.</summary>
    internal RepositoryBindings And(IEnumerable<TeamBinding> others) => new(bindings.Concat(others), open.Archived);

    /// <summary>The same bindings, with these spaces archived.</summary>
    internal RepositoryBindings Archiving(ArchivedSpaces archived) => new(bindings, archived);

    /// <summary>The bindings of the spaces archived alone, as they will cover once these are restored.</summary>
    internal RepositoryBindings OnceRestored() => new(bindings.Where(binding => open.Archived.Contain(binding.TeamSpace)), ArchivedSpaces.None);

    /// <summary>The spaces archived.</summary>
    internal ArchivedSpaces Archived => open.Archived;

    /// <summary>Every binding, in the order they were bound, those of the spaces archived included.</summary>
    internal IReadOnlyList<TeamBinding> All => bindings;

    /// <summary>The bindings that cover this repository: those that name it, then those of its owner.</summary>
    internal IReadOnlyList<TeamBinding> Covering(RepositoryName repository) =>
        [.. open.Named(repository.Compared).Concat(open.Named(null)).Where(binding => binding.Covers(repository))];

    /// <summary>What is bound to this team space, in the order it was bound; nothing while it is archived.</summary>
    internal IReadOnlyList<RepositoryScope> ScopesOf(TeamSpaceId space) => open.Archived.Contain(space) ? [] : NotedOf(space);

    /// <summary>What is bound to this team space, archived or not, in the order it was bound.</summary>
    internal IReadOnlyList<RepositoryScope> NotedOf(TeamSpaceId space) => [.. bindings.Where(binding => binding.TeamSpace == space).Select(binding => binding.Scope)];
}
