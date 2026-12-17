namespace Foundry.Api.Settings;

/// <summary>The storage of the instance as JSON: its mode, and whether its database answers (null in file mode).</summary>
internal sealed record StorageConnectionView(string Mode, bool? Reachable);
