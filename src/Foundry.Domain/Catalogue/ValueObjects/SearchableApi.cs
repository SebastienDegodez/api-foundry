using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of a view of the catalogue as its search knows it (FR-106, FR-103): how the view names it, and the operations the
/// projection described for its version in force, none when it described none.
/// </summary>
public sealed record SearchableApi(ApiLabel Label, ValueList<SearchableOperation> Operations)
{
    /// <summary>An API of the internal view, also found by the teams that own it (EP-002-S03).</summary>
    public SearchableApi(CatalogueEntry entry, ValueList<SearchableOperation> operations)
        : this(new ApiLabel(entry.Api.Identity, [.. entry.Owner().Teams.Select(team => team.Value)]), operations)
    {
    }

    /// <summary>
    /// The names a search can find in this API, once each: the API, also found by the teams its view says own it; each
    /// operation, also found by its group; each field of each operation.
    /// </summary>
    internal IEnumerable<IndexedName> Names() =>
        ((IEnumerable<IndexedName>)[
            IndexedName.Of(new SearchHit(Label.Api, HitSpot.TheApi), Label.Teams),
            .. Operations.SelectMany(operation => operation.Names(Label.Api))])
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

    internal IEnumerable<IndexedName> Names(ApiIdentity api) =>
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

/// <summary>An API of a view of the catalogue, and the teams that own it, none in a view that does not say it.</summary>
public sealed record ApiLabel(ApiIdentity Api, ValueList<string> Teams)
{
    /// <summary>An API whose view names no team.</summary>
    public ApiLabel(ApiIdentity api)
        : this(api, [])
    {
    }
}
