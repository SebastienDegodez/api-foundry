using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// Which issuers may federate a partner company on this instance (FR-603, Q2). Internal, never a partner's: the OIDC issuer
/// of the instance (<c>FOUNDRY_OIDC_AUTH_SERVER_URL</c>), and the issuer of the identity of the administrator who declares,
/// which is the name the provider gives itself when Foundry reaches it at another address. <c>http</c> only when
/// <c>foundry.partner-issuers.test-network</c> (<c>FOUNDRY_PARTNER_ISSUERS_TEST_NETWORK</c>) is <c>true</c>.
/// </summary>
internal sealed class InstancePartnerIssuers(IConfiguration configuration, Func<ClaimsPrincipal> currentUser) : IPartnerIssuerSettings
{
    /// <summary>
    /// The setting of a test or demonstration instance, whose partner issuers are on a network of its own: their address may
    /// be <c>http</c> and private. Off by default, never on in production.
    /// </summary>
    internal const string TestNetworkSetting = "foundry.partner-issuers.test-network";

    private const string InternalIssuer = "FOUNDRY_OIDC_AUTH_SERVER_URL";

    public PartnerDeclarationRules Rules() => new(
        new[] { configuration[InternalIssuer], currentUser().FindFirst(ClaimsUserAuthorization.IssuerClaim)?.Value }.Select(PartnerIssuer.Read).OfType<PartnerIssuer>(),
        AllowsTestNetwork(configuration));

    /// <summary>Whether the instance is a test one: refused at the start, naming the setting, for a value that is no boolean.</summary>
    internal static bool AllowsTestNetwork(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, TestNetworkSetting) is { Length: > 0 } text
        && (bool.TryParse(text, out var allowed) ? allowed : throw new ArgumentException($"{TestNetworkSetting}: {text} is neither true nor false", nameof(configuration)));
}
