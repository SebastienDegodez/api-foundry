using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Who signs the OIDC tokens of the workflows of the GitHub whose SDK repositories Foundry starts the CI of, and for whom
/// (EP-007): the issuer (<see cref="Issuer"/>) is <c>https://token.actions.githubusercontent.com</c> for github.com, or
/// <c>https://host/_services/token</c> for the GitHub Enterprise Server of <c>foundry.github.url</c>, never another; the audience
/// (<see cref="Foundry"/>) is the address a browser and a CI reach Foundry at (<c>foundry.public-url</c>).
/// </summary>
internal sealed record GitHubWorkflows(string Issuer, string Foundry)
{
    /// <summary>The setting of the public address of Foundry.</summary>
    public const string PublicAddress = "foundry.public-url";

    private const string PublicGitHubIssuer = "https://token.actions.githubusercontent.com";

    /// <summary>
    /// None without a GitHub App, which reads the SDK repositories, or without the public address of Foundry, which their tokens
    /// are for: no token of a workflow is then accepted. An address that is none stops the start, naming its setting.
    /// </summary>
    public static GitHubWorkflows? Of(IConfiguration configuration)
    {
        if (AddressOf(configuration) is not { } foundry || FoundrySettings.Text(configuration, "foundry.github-app.id") is not { Length: > 0 })
        {
            return null;
        }

        var api = new Uri(FoundrySettings.Text(configuration, "foundry.github.url") is { Length: > 0 } address ? address : "https://api.github.com");
        return new GitHubWorkflows(IssuerOf(api), foundry);
    }

    /// <summary>The public address of Foundry, without its closing slash; none when unset.</summary>
    public static string? AddressOf(IConfiguration configuration)
    {
        var written = FoundrySettings.Text(configuration, PublicAddress)?.Trim();
        if (string.IsNullOrEmpty(written))
        {
            return null;
        }

        return Uri.TryCreate(written, UriKind.Absolute, out var address) && ForgeHttp.Secure(address) && address is { Query: "", Fragment: "", UserInfo: "" }
            ? written.TrimEnd('/')
            : throw new ArgumentException($"{PublicAddress} must be an https address without a query: the CI of the SDK repositories sends its identity there", nameof(configuration));
    }

    /// <summary>The issuer of the GitHub of this API: that of its own host for a GitHub Enterprise Server (<c>…/api/v3</c>), else that of github.com.</summary>
    internal static string IssuerOf(Uri api) =>
        api.AbsolutePath.TrimEnd('/').EndsWith("/api/v3", StringComparison.OrdinalIgnoreCase) ? new Uri(api, "/_services/token").AbsoluteUri : PublicGitHubIssuer;
}
