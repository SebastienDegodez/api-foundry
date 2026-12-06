namespace Foundry.Domain.Design;

/// <summary>What a grounded step calls: its id and its operation with the chosen example.</summary>
public sealed record StepCall(StepId Id, ChosenExample Example);
