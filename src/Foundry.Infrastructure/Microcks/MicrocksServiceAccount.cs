using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Addresses;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The read-only service account Foundry reads Microcks with: a client of Microcks' Keycloak realm, used with the
/// client-credentials grant at the token endpoint Foundry is configured with. Foundry never takes that endpoint from
/// Microcks: a Microcks that is not the expected one could otherwise make Foundry send its secret anywhere. Without a
/// token endpoint, Foundry reads a Microcks without Keycloak anonymously. A secret only travels over HTTPS; plain HTTP is
/// accepted on the loopback interface only (a Keycloak in a test container).
/// </summary>
internal sealed record MicrocksServiceAccount
{
    private static readonly string[] Loopback = ["localhost", "127.0.0.1", "[::1]", "::1"];

    public MicrocksServiceAccount(Uri? tokenEndpoint, string clientId, string clientSecret)
    {
        TokenEndpoint = tokenEndpoint is not null && clientSecret.Length != 0 && !Secure(tokenEndpoint)
            ? throw new ArgumentException("The Microcks token endpoint must use https to receive the client secret: " + tokenEndpoint, nameof(tokenEndpoint))
            : tokenEndpoint;
        ClientId = clientId;
        ClientSecret = clientSecret;
    }

    public Uri? TokenEndpoint { get; }

    public string ClientId { get; }

    public string ClientSecret { get; }

    /// <summary>No token: a Microcks without Keycloak.</summary>
    public static MicrocksServiceAccount Anonymous() => new(null, string.Empty, string.Empty);

    /// <summary>The account whose secret is the content of a file mounted from an existing Kubernetes Secret; without a file, an empty secret.</summary>
    public static MicrocksServiceAccount WithSecretFile(Uri? tokenEndpoint, string clientId, string? secretFile) =>
        new(tokenEndpoint, clientId, secretFile is null ? string.Empty : Read(secretFile));

    /// <summary>Never the secret: only whether there is one.</summary>
    public override string ToString() =>
        $"MicrocksServiceAccount[tokenEndpoint={TokenEndpoint}, clientId={ClientId}, clientSecret={(ClientSecret.Length == 0 ? string.Empty : "****")}]";

    private static bool Secure(Uri endpoint) =>
        string.Equals(endpoint.Scheme, "https", StringComparison.OrdinalIgnoreCase)
        || (string.Equals(endpoint.Scheme, "http", StringComparison.OrdinalIgnoreCase) && Loopback.Contains(WrittenHost(endpoint)));

    /// <summary>The host as written (<c>LOCALHOST</c> is not <c>localhost</c>), empty when the URL names none.</summary>
    private static string WrittenHost(Uri endpoint)
    {
        try
        {
            return ImporterUrl.Parse(endpoint.OriginalString).Host ?? string.Empty;
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }

    private static string Read(string file)
    {
        try
        {
            return File.ReadAllText(file).Trim();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The path only: never the content.
            throw new IOException("Cannot read the Microcks client secret file " + ContractAudits.ContractFiles.Displayed(file), failure);
        }
    }
}
