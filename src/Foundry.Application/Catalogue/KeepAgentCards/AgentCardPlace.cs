using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Where the team that owns an API writes the card of its agent: the folder of its contract, and the names the card may have there.</summary>
public sealed record AgentCardPlace(RepositoryFolder Folder, AgentCardName Name);
