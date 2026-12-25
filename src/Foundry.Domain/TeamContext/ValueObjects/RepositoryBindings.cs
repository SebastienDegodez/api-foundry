using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The bindings of repositories to team spaces, in the order they were bound, each found by the repository it names.</summary>
internal sealed class RepositoryBindings
{
    private readonly ValueList<TeamBinding> bindings;
    private readonly ILookup<string?, TeamBinding> byName;

    internal RepositoryBindings(IEnumerable<TeamBinding> bindings)
    {
        this.bindings = new ValueList<TeamBinding>(bindings);
        byName = this.bindings.ToLookup(binding => binding.Scope.Repository()?.Compared);
    }

    /// <summary>Every binding, in the order they were bound.</summary>
    internal IReadOnlyList<TeamBinding> All => bindings;

    /// <summary>The bindings that cover this repository: those that name it, then those of its owner.</summary>
    internal IReadOnlyList<TeamBinding> Covering(RepositoryName repository) =>
        [.. byName[repository.Compared].Concat(byName[null]).Where(binding => binding.Covers(repository))];
}
