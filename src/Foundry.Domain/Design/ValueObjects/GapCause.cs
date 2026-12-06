namespace Foundry.Domain.Design;

/// <summary>What caused a coverage gap: the technique that tried, and why it could not cover.</summary>
public sealed record GapCause(ExampleLabel Label, GapReason Reason);
