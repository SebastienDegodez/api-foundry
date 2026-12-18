using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of the catalogue as its search knows it (FR-106, FR-103): its entry, and the operations the projection described
/// for its version in force, none when it described none.
/// </summary>
public sealed record SearchableApi(CatalogueEntry Entry, ValueList<SearchableOperation> Operations)
{
    /// <summary>
    /// The names a search can find in this API, once each: the API, also found by the teams that own it (EP-002-S03); each
    /// operation, also found by its group; each field of each operation.
    /// </summary>
    internal IEnumerable<IndexedName> Names() =>
        ((IEnumerable<IndexedName>)[
            IndexedName.Of(new SearchHit(Entry, HitSpot.TheApi), Entry.Owner().Teams.Select(team => team.Value)),
            .. Operations.SelectMany(operation => operation.Names(Entry))])
            .DistinctBy(name => name.Hit.Spot);
}

/// <summary>
/// An operation of an API, as its page names it, with its group, and the names of the fields of its request (FR-103).
/// </summary>
public sealed record SearchableOperation(OperationLabel Label, ValueList<string> Fields)
{
    /// <summary>An operation outside any group.</summary>
    public SearchableOperation(string name, ValueList<string> fields)
        : this(new OperationLabel(name, null), fields)
    {
    }

    /// <summary>How the page of the operation names it.</summary>
    public string Name => Label.Name;

    internal IEnumerable<IndexedName> Names(CatalogueEntry api) =>
        [
            IndexedName.Of(new SearchHit(api, new HitSpot(Name, null)), Label.Groups()),
            .. Fields.Select(field => IndexedName.Of(new SearchHit(api, new HitSpot(Name, field)), [])),
        ];
}

/// <summary>How the page of an operation names it, and its group (its first tag), none when the contract gives none.</summary>
public sealed record OperationLabel(string Name, string? Group)
{
    internal IEnumerable<string> Groups() => Group is null ? [] : [Group];
}
