namespace Foundry.Domain.Traffic;

/// <summary>
/// What an observed request names: its path (<c>/pastry/Millefeuille</c>) and its query, if any (<c>size=S</c>),
/// OpenTelemetry's <c>url.path</c> and <c>url.query</c>.
/// </summary>
public sealed record RequestTarget(string Path, string? Query)
{
    /// <summary>The names of the credential parameters its query carries unmasked (§11 Données, E2.17).</summary>
    internal IEnumerable<string> ExposedCredentials(CredentialQuery credentials) => credentials.Exposed(Query);

    /// <summary>The same target without the credential parameters of its query.</summary>
    internal RequestTarget WithoutCredentials(CredentialQuery credentials) => new(Path, credentials.WithoutCredentials(Query));
}
