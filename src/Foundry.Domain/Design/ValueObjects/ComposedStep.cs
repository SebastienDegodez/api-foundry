namespace Foundry.Domain.Design;

/// <summary>A step of a scenario and what the contract made of it.</summary>
public sealed record ComposedStep(StepHeading Heading, IStepVerdict Verdict);
