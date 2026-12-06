namespace Foundry.Application.Proposal;

/// <summary>Read Model: the file of a consolidated OpenAPI, its name and YAML text.</summary>
public sealed record TrafficContractFile(string Name, string Content);
