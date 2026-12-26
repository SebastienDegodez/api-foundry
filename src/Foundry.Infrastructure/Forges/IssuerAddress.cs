using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Forges;

/// <summary>An address the settings of the platform write for the OIDC tokens of the pipelines of a forge (EP-007): their issuer, or whom they are for.</summary>
internal static class IssuerAddress
{
    /// <summary>
    /// The address of this setting, without its closing slash; none when unset; refused, naming the setting and its <paramref name="use"/>,
    /// when no token may travel to it.
    /// </summary>
    public static string? Written(IConfiguration configuration, string setting, string use)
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
