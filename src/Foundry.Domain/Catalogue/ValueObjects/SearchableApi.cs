using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of a view of the catalogue as its search knows it (FR-106, FR-103): how the view names it, and the operations the
/// projection described for its version in force, none when it described none, with what its agent can do.
/// </summary>
public sealed record SearchableApi(ApiLabel Label, SearchableContents Contents)
{
    /// <summary>An API no agent is known to serve.</summary>
    public SearchableApi(ApiLabel label, ValueList<SearchableOperation> operations)
        : this(label, new SearchableContents(operations, []))
    {
    }

    /// <summary>
    /// An API of the internal view, also found by the teams that own it (EP-002-S03) and by what its contract says of the whole of it; one no team owns is found
    /// by its name alone (A4.2).
    /// </summary>
    public SearchableApi(CatalogueEntry entry, SearchableContents contents, ValueList<string> said)
        : this(new ApiLabel(entry.Api.Identity, entry.Owner().IsCommon() ? [] : [.. entry.Owner().Teams.Select(team => team.Value), .. said]), contents)
    {
    }

    /// <summary>An API of the internal view no agent is known to serve.</summary>
    public SearchableApi(CatalogueEntry entry, ValueList<SearchableOperation> operations)
        : this(entry, new SearchableContents(operations, []), [])
    {
    }

    /// <summary>
    /// The names a search can find in this API, once each: the API, also found by the teams its view says own it and by what its contract says of it; each
    /// operation, also found by its group and the words it carries; each field of each operation; each skill of its agent, also found by what it does and its keywords.
    /// </summary>
    internal IEnumerable<IndexedName> Names() =>
        ((IEnumerable<IndexedName>)[
            IndexedName.Of(new SearchHit(Label.Api, HitSpot.TheApi), Label.AlsoFoundBy),
            .. Contents.Operations.SelectMany(operation => operation.Names(Label.Api)),
            .. Contents.SkillNames(Label.Api)])
            .DistinctBy(name => name.Hit.Spot);
}

/// <summary>What a search finds inside an API: its operations, and what its agent can do.</summary>
public sealed record SearchableContents(ValueList<SearchableOperation> Operations, ValueList<AgentSkill> Skills)
{
    /// <summary>The longest name of a skill a result shows: a card may write one as long as itself.</summary>
    private const int LongestSkill = 120;

    /// <summary>Each name of a skill once: two skills of the same name are found by the words of either.</summary>
    internal IEnumerable<IndexedName> SkillNames(ApiIdentity api) => Skills
        .GroupBy(skill => skill.Name.CutAfter(LongestSkill), StringComparer.Ordinal)
        .Select(named => IndexedName.Of(new SearchHit(api, new SkillHit(named.Key)), named.SelectMany(skill => skill.Tags.Append(skill.Description))));
}

/// <summary>
/// An operation of an API, as its page names it, with its group, and the names of what it carries (FR-103).
/// </summary>
public sealed record SearchableOperation(OperationLabel Label, SearchedNames Carried)
{
    /// <summary>An operation found by its name and its group alone, with the fields of its request.</summary>
    public SearchableOperation(OperationLabel label, ValueList<string> fields)
        : this(label, new SearchedNames(fields, []))
    {
    }

    /// <summary>An operation outside any group.</summary>
    public SearchableOperation(string name, ValueList<string> fields)
        : this(new OperationLabel(name, null), fields)
    {
    }

    /// <summary>How the page of the operation names it.</summary>
    public string Name => Label.Name;

    internal IEnumerable<IndexedName> Names(ApiIdentity api) =>
        [
            IndexedName.Of(new SearchHit(api, new OperationHit(Name)), Label.Groups().Concat(Carried.Words)),
            .. Carried.Fields.Select(field => IndexedName.Of(new SearchHit(api, new FieldHit(Name, field)), [])),
        ];
}

/// <summary>
/// What an operation carries: the names of its fields, each found by itself, and the words by which the operation is found, the names of its messages
/// for an Events API, those of its types or of its messages and its description for a GraphQL or a gRPC one.
/// </summary>
public sealed record SearchedNames(ValueList<string> Fields, ValueList<string> Words);

/// <summary>How the page of an operation names it, and its group (its first tag), none when the contract gives none.</summary>
public sealed record OperationLabel(string Name, string? Group)
{
    internal IEnumerable<string> Groups() => Group is null ? [] : [Group];
}

/// <summary>An API of a view of the catalogue, and what it is also found by: the teams that own it and what its contract says of it, none in a view that does not say it.</summary>
public sealed record ApiLabel(ApiIdentity Api, ValueList<string> AlsoFoundBy)
{
    /// <summary>An API found by its name alone.</summary>
    public ApiLabel(ApiIdentity api)
        : this(api, [])
    {
    }
}
