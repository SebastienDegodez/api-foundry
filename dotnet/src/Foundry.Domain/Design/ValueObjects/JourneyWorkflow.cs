namespace Foundry.Domain.Design;

/// <summary>A journey and the workflow of its proposed sequence.</summary>
public sealed record JourneyWorkflow(Journey Journey, ScenarioWorkflow Workflow);
