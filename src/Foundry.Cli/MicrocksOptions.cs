namespace Foundry.Cli;

/// <summary>The options of the Microcks source; each defaults to its FOUNDRY_* variable.</summary>
internal sealed record MicrocksOptions(string? Url, string? ClientId, string? ClientSecretFile, string? TokenUrl);
