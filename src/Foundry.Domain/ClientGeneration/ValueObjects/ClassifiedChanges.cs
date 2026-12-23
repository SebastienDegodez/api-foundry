using System.Collections;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The changes between two versions of a contract, first-class collection, in the order of the portal (FR-505).</summary>
public sealed class ClassifiedChanges(IEnumerable<ClassifiedChange> changes) : IEnumerable<ClassifiedChange>
{
    private readonly IReadOnlyList<ClassifiedChange> changes = [.. changes];

    public static ClassifiedChanges None => new([]);

    /// <summary>Those that break a client generated with these filters, the only ones a migration is about.</summary>
    public ClassifiedChanges Breaking(GenerationFilters filters) => new(changes.Where(change => change.Breaks(filters)));

    public IEnumerator<ClassifiedChange> GetEnumerator() => changes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
