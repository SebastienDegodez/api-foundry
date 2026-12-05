namespace Foundry.Domain.Proposal;

/// <summary>One line of a difference: how it changes, and its text (E5.3).</summary>
public sealed record LineDifference(LineChange Change, string Text);
