namespace Foundry.Application.Catalogue;

/// <summary>
/// The compatibility of a proposed contract with the one in force, as the catalogue reads it (FR-301, E1.14): by the
/// algorithm it cites (<c>diff.classifier v1</c>), <c>unchanged</c>, <c>compatible</c>, <c>risky</c>, <c>breaking</c> or
/// <c>unavailable</c>; the current version and the one suggested, empty when the current one is not numbered; each change,
/// the most severe first.
/// </summary>
public sealed record CatalogueCompatibility(
    string Algorithm,
    string Compatibility,
    string CurrentVersion,
    string SuggestedVersion,
    IReadOnlyList<CatalogueCompatibilityChange> Changes)
{
    /// <summary>What was not compared, in an Events contract or a GraphQL schema: the compatibility says nothing of it.</summary>
    public IReadOnlyList<CatalogueUncomparedPlace> NotCompared { get; init; } = [];

    /// <summary>Each type of a GraphQL schema that changes, with the operations that lead to it.</summary>
    public IReadOnlyList<CatalogueReachedType> Reached { get; init; } = [];
}

/// <summary>A type of a GraphQL schema that changes (<c>TYPE Film</c>), and the operations that lead to it (<c>QUERY film</c>).</summary>
public sealed record CatalogueReachedType(string Type, IReadOnlyList<string> Operations);

/// <summary>A place that was not compared: its operation, its part, its location under that part, why, and the language or the reference that explains it.</summary>
public sealed record CatalogueUncomparedPlace(string Operation, string Part, IReadOnlyList<string> Location, string Kind, string Value);

/// <summary>One change of a proposed contract (E1.14): its operation, its part, its location under that part, its kind, its value, its sign and its verdict.</summary>
public sealed record CatalogueCompatibilityChange(
    string Operation,
    string Part,
    IReadOnlyList<string> Location,
    string Kind,
    string Value,
    string Sign,
    string Verdict);
