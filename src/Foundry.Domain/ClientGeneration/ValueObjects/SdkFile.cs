namespace Foundry.Domain.ClientGeneration;

/// <summary>One file of an SDK repository: its path from the root of the repository, with forward slashes, and its text.</summary>
public sealed record SdkFile(string Path, string Content);
