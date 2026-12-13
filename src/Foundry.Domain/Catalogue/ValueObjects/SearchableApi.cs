using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of the catalogue as its search knows it (FR-106, FR-103): its entry, and the operations the projection described
/// for its version in force, none when it described none.
/// </summary>
public sealed record SearchableApi(CatalogueEntry Entry, ValueList<SearchableOperation> Operations)
{
    /// <summary>The names a search can find in this API: the API, each operation, each field of each operation, once each.</summary>
    internal IEnumerable<SearchHit> Hits() =>
        Operations.SelectMany(operation => operation.Spots())
            .Prepend(HitSpot.TheApi)
            .Distinct()
            .Select(spot => new SearchHit(Entry, spot));
}

/// <summary>An operation of an API, as its page names it, and the names of the fields of its request (FR-103).</summary>
public sealed record SearchableOperation(string Name, ValueList<string> Fields)
{
    internal IEnumerable<HitSpot> Spots() =>
        Fields.Select(field => new HitSpot(Name, field)).Prepend(new HitSpot(Name, null));
}
