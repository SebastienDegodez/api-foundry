using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The bindings that cover something: those of the team spaces that are not archived, found by the repository they name.</summary>
internal sealed class OpenBindings
{
    private readonly ILookup<string?, TeamBinding> byName;

    internal OpenBindings(IEnumerable<TeamBinding> bindings, ArchivedSpaces archived)
    {
        Archived = archived;
        byName = bindings.Where(binding => !archived.Contain(binding.TeamSpace)).ToLookup(binding => binding.Scope.Repository()?.Compared);
    }

    /// <summary>The spaces archived.</summary>
    internal ArchivedSpaces Archived { get; }

    /// <summary>Those that name this repository, in the order they were bound; those of every repository of an owner for none.</summary>
    internal IEnumerable<TeamBinding> Named(string? compared) => byName[compared];
}
