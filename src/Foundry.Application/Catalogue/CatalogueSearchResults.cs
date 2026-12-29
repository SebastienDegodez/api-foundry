using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>What the search of a view of the catalogue reads and answers, the internal view as the view of a partner company (FR-106).</summary>
internal static class CatalogueSearchResults
{
    /// <summary>An operation as a search finds it: its name, its group, the names of the fields of its request.</summary>
    internal static SearchableOperation Searchable(this CatalogueOperation operation) =>
        new(new OperationLabel(operation.Name, operation.Group), [.. operation.Fields.Select(field => field.Name)]);

    /// <summary>What was found there: an API, an operation, a field or a skill of an agent.</summary>
    internal static CatalogueSearchResultKind Kind(this HitSpot spot) => spot switch
    {
        SkillHit => CatalogueSearchResultKind.Skill,
        FieldHit => CatalogueSearchResultKind.Field,
        OperationHit => CatalogueSearchResultKind.Operation,
        _ => CatalogueSearchResultKind.Api,
    };
}
