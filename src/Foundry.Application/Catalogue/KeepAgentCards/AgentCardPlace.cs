namespace Foundry.Application.Catalogue;

/// <summary>Where the team that owns an API writes the card of its agent: the folder of its contract, and the name of the file of the contract, that may name the card there.</summary>
public sealed record AgentCardPlace(RepositoryFolder Folder, string Contract);
