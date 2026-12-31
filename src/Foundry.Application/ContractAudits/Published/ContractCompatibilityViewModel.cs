namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The compatibility of a proposed contract with the one it replaces (E1.14), by the algorithm it cites
/// (<c>diff.classifier v1</c>, E1.12): <c>unchanged</c>, <c>compatible</c>, <c>risky</c> or <c>breaking</c>, or
/// <c>unavailable</c> when a text could not be read or was too large to compare; the current version and the one
/// suggested, empty when the current one is not numbered; each change, the most severe first.
/// </summary>
public sealed record ContractCompatibilityViewModel(
    string Algorithm,
    string Compatibility,
    string CurrentVersion,
    string SuggestedVersion,
    IReadOnlyList<CompatibilityChangeViewModel> Changes)
{
    /// <summary>The compatibility of a contract whose shape cannot be read, or would be too large to compare: never a guess, never a refusal of what shows it.</summary>
    public const string Unavailable = "unavailable";

    /// <summary>What was not compared, in an Events contract or a GraphQL schema: the compatibility says nothing of it.</summary>
    public IReadOnlyList<UncomparedPlaceViewModel> NotCompared { get; init; } = [];

    /// <summary>Each type of a GraphQL schema that changes, with the operations that lead to it: a change of it is a change of theirs.</summary>
    public IReadOnlyList<ReachedTypeViewModel> Reached { get; init; } = [];
}
