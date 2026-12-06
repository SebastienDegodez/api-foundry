namespace Foundry.Domain.Design;

/// <summary>The inputs a step takes from earlier steps and its success criteria.</summary>
public sealed record StepWiring(ChainedInputs Inputs, StepCriteria Criteria);
