namespace Foundry.Api.Settings;

/// <summary>
/// The Microcks of the instance as JSON: whether one is configured, its address, the service account Foundry reads it with,
/// whether it answers (null when its address cannot be asked). Java: <c>MicrocksProbe.MicrocksConnection</c>.
/// </summary>
internal sealed record MicrocksConnectionView(bool Configured, string? Url, string? ServiceAccount, bool? Reachable);
