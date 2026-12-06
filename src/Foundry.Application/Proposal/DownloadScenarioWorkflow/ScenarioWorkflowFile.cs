namespace Foundry.Application.Proposal;

/// <summary>Read Model: the file of an Arazzo workflow, its name and YAML text.</summary>
public sealed record ScenarioWorkflowFile(string Name, string Content);
