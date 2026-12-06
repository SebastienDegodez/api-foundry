namespace Foundry.Domain.Design;

/// <summary>The step whose response gives an output, and the origin of its link.</summary>
public sealed record OutputSource(StepId Step, LinkSource Origin);
