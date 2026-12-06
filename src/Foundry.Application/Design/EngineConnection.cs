namespace Foundry.Application.Design;

/// <summary>
/// How an enabled AI engine is reached, as the administrator reads it: its endpoint (an executable, a base URL) and
/// where its secret comes from (an environment variable, a key file), never the secret itself (E4.5).
/// </summary>
public sealed record EngineConnection(string Endpoint, string Credential);
