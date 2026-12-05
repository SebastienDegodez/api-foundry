namespace Foundry.Domain.Design;

/// <summary>A step of a scenario: its rank from 1 and its text.</summary>
public sealed record StepHeading(int Position, string Text);
