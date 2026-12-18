namespace Foundry.Domain.Catalogue;

/// <summary>
/// The explanation of a migration guide as the owner team accepted it, corrected or as proposed (FR-304): what changes and
/// how to adapt a call, in the words of the team.
/// </summary>
public sealed record GuideExplanation(string Text);
