namespace Foundry.Domain.Design;

/// <summary>An operation of the contract and the named example a step takes from it.</summary>
public sealed record ChosenExample(WorkflowOperation Operation, NamedExample Example);
