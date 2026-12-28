namespace Foundry.Domain.Catalogue;

/// <summary>A file a team wrote beside the contract of its API, a guide or the card of its agent: its name, and its content as the forge identifies it.</summary>
public sealed record RepositoryFile(string Name, RepositoryContent Content);
