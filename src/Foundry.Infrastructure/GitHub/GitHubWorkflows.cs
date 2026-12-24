using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Who signs the OIDC tokens of the workflows of the GitHub whose SDK repositories Foundry starts the CI of, and for whom
/// (EP-007). The issuer (<see cref="Issuer"/>) is that of the GitHub of <c>foundry.github.url</c>, never another one's, whose
/// identifiers of repositories name other repositories: <c>https://token.actions.githubusercontent.com</c> for
/// <c>https://api.github.com</c>, <c>https://token.actions.SUBDOMAIN.ghe.com</c> for <c>https://api.SUBDOMAIN.ghe.com</c> (GitHub
/// Enterprise Cloud with data residency), <c>https://host/_services/token</c> for the GitHub Enterprise Server
/// <c>https://host/api/v3</c>; or the one written in <c>foundry.github.actions-issuer</c>, for an enterprise that has an issuer of its
/// own (<c>https://token.actions.githubusercontent.com/octocat-inc</c>). The audience (<see cref="Foundry"/>) is the address a browser
/// and a CI reach Foundry at (<c>foundry.public-url</c>).
/// </summary>
internal sealed record GitHubWorkflows(string Issuer, string Foundry)
{
    /// <summary>The setting of the public address of Foundry.</summary>
    public const string PublicAddress = "foundry.public-url";

    /// <summary>The setting of the issuer of the tokens of the workflows, when it is not the one GitHub gives by default.</summary>
    public const string IssuerSetting = "foundry.github.actions-issuer";

    private const string PublicApi = "https://api.github.com";

    /// <summary>
    /// None without a GitHub App, which reads the SDK repositories, or without the public address of Foundry, which their tokens
    /// are for: no token of a workflow is then accepted. An address that is none, or a GitHub whose issuer cannot be told, stops
    /// the start, naming its setting.
    /// </summary>
    public static GitHubWorkflows? Of(IConfiguration configuration)
    {
        if (AddressOf(configuration) is not { } foundry || FoundrySettings.Text(configuration, "foundry.github-app.id") is not { Length: > 0 })
        {
            return null;
        }

        return new GitHubWorkflows(Written(configuration, IssuerSetting, "it is the issuer of the OIDC tokens of the workflows")
            ?? IssuerOf(new Uri(FoundrySettings.Text(configuration, "foundry.github.url") is { Length: > 0 } address ? address : PublicApi)), foundry);
    }

    /// <summary>The public address of Foundry, without its closing slash; none when unset.</summary>
    public static string? AddressOf(IConfiguration configuration) =>
        Written(configuration, PublicAddress, "the CI of the SDK repositories sends its identity there");

    /// <summary>The issuer of the workflows of the GitHub of this API; refused when this address is of no GitHub whose issuer is known.</summary>
    internal static string IssuerOf(Uri api)
    {
        var path = api.AbsolutePath.TrimEnd('/');
        if (path.Equals("/api/v3", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(api, "/_services/token").AbsoluteUri;
        }

        return (path, api.IsDefaultPort, api.Host.Split('.')) switch
        {
            ("", true, ["api", "github", "com"]) => "https://token.actions.githubusercontent.com",
            ("", true, ["api", var subdomain, "ghe", "com"]) => "https://token.actions." + subdomain + ".ghe.com",
            _ => throw new ArgumentException($"foundry.github.url names neither https://api.github.com, https://api.SUBDOMAIN.ghe.com nor a GitHub Enterprise Server (https://host/api/v3): "
                + $"write the issuer of the OIDC tokens of its workflows in {IssuerSetting}, or leave {PublicAddress} empty", nameof(api)),
        };
    }

    /// <summary>The address of this setting, without its closing slash; none when unset; refused when no token may travel to it.</summary>
    private static string? Written(IConfiguration configuration, string setting, string use)
    {
        var written = FoundrySettings.Text(configuration, setting)?.Trim();
        if (string.IsNullOrEmpty(written))
        {
            return null;
        }

        return Uri.TryCreate(written, UriKind.Absolute, out var address) && ForgeHttp.Secure(address) && address is { Query: "", Fragment: "", UserInfo: "" }
            ? written.TrimEnd('/')
            : throw new ArgumentException($"{setting} must be an https address without a query: {use}", nameof(configuration));
    }
}
