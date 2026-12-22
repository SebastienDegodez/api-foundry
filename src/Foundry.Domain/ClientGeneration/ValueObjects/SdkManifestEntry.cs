namespace Foundry.Domain.ClientGeneration;

/// <summary>One line of the manifest of an SDK repository: a path (a folder ends with a slash) and who owns it.</summary>
public sealed record SdkManifestEntry(string Path, SdkOwnership Ownership);
