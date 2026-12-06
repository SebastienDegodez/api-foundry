namespace Foundry.Domain.Design;

/// <summary>A step of an existing Arazzo, its rank from 1 and its <c>stepId</c>, and what it is given.</summary>
public sealed record CompletedStep(StepHeading Heading, IStepOutcome Outcome);
