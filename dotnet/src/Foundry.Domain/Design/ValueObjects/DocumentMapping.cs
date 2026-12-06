namespace Foundry.Domain.Design;

/// <summary>A mapping of a generated document: its entries, keys in their order.</summary>
public sealed record DocumentMapping : IDocumentNode
{
    public DocumentMapping(IReadOnlyDictionary<string, IDocumentNode> entries)
    {
        Entries = OrderedMaps.Copy(entries);
    }

    /// <summary>Its entries, keys in their order.</summary>
    public IReadOnlyDictionary<string, IDocumentNode> Entries { get; }

    public bool Equals(DocumentMapping? other) => other is not null && OrderedMaps.SameEntries(Entries, other.Entries);

    public override int GetHashCode() => OrderedMaps.EntriesHash(Entries);
}
