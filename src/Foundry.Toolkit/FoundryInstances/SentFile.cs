namespace Foundry.Toolkit.FoundryInstances;

/// <summary>A file sent to a Foundry instance, already read: the name it is sent under, with no directory, and its bytes.</summary>
public sealed record SentFile(string Name, byte[] Content);
