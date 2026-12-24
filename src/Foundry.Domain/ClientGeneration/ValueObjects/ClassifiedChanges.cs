using System.Collections;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The changes between two versions of a contract and the guides published of them, first-class collection, in the order of the portal (FR-505).</summary>
public sealed class ClassifiedChanges(IEnumerable<ClassifiedChange> changes, PublishedGuides guides) : IEnumerable<ClassifiedChange>
{
    private readonly IReadOnlyList<ClassifiedChange> changes = [.. changes];

    public ClassifiedChanges(IEnumerable<ClassifiedChange> changes)
        : this(changes, PublishedGuides.None)
    {
    }

    public static ClassifiedChanges None => new([]);

    /// <summary>The guides published of these changes.</summary>
    public PublishedGuides Guides { get; } = guides;

    /// <summary>Those that break a client generated with these filters, the only ones a migration is about.</summary>
    public ClassifiedChanges Breaking(GenerationFilters filters) => new(changes.Where(change => change.Breaks(filters)), Guides);

    public IEnumerator<ClassifiedChange> GetEnumerator() => changes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
