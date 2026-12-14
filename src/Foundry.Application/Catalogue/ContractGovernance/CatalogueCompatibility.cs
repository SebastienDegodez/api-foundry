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
    IReadOnlyList<CatalogueCompatibilityChange> Changes);

/// <summary>One change of a proposed contract (E1.14): its operation, its part, its location under that part, its kind, its value, its sign and its verdict.</summary>
public sealed record CatalogueCompatibilityChange(
    string Operation,
    string Part,
    IReadOnlyList<string> Location,
    string Kind,
    string Value,
    string Sign,
    string Verdict);
