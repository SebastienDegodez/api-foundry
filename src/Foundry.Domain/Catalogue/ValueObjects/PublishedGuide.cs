namespace Foundry.Domain.Catalogue;

/// <summary>
/// A migration guide as the owner team accepted it, which is what is published (FR-304): its explanation, corrected or as
/// proposed, and its calls before and after; none when no verified example illustrated the change.
/// </summary>
public sealed record PublishedGuide(GuideExplanation Explanation, MigrationCalls? Calls);
