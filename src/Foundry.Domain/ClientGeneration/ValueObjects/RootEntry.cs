namespace Foundry.Domain.ClientGeneration;

/// <summary>One entry at the root of a repository: its name, and whether it is a folder.</summary>
public sealed record RootEntry(string Name, bool Folder);
