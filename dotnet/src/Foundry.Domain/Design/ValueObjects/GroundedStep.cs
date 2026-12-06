namespace Foundry.Domain.Design;

/// <summary>A step grounded in the contract: what it calls and how it is wired.</summary>
public sealed record GroundedStep(StepCall Call, StepWiring Wiring) : IStepVerdict;
