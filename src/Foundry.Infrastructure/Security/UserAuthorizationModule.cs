using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// Composition of the user's rights (<see cref="IUserAuthorization"/>): the entry point gives how to find the current user
/// (the identity of the HTTP request), the setting <c>foundry.admin.group</c> (<c>FOUNDRY_ADMIN_GROUP</c>, default
/// <c>foundry-admins</c>) names the administrators' group, and the partner companies the entry point knows (FR-603) name the
/// federated issuers whose identities are partners'. Also the issuers that may federate one (<see cref="IPartnerIssuerSettings"/>).
/// </summary>
public static class UserAuthorizationModule
{
    /// <summary>The setting naming the OIDC group of the instance's administrators.</summary>
    public const string AdministratorsGroupSetting = "foundry.admin.group";

    private const string DefaultAdministratorsGroup = "foundry-admins";

    public static IServiceCollection AddUserAuthorizationModule(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser,
        Func<IServiceProvider, PartnerCompanies> partners)
    {
        var group = FoundrySettings.Text(configuration, AdministratorsGroupSetting) is { Length: > 0 } named ? named : DefaultAdministratorsGroup;
        services.TryAddSingleton<IUserAuthorization>(provider => new ClaimsUserAuthorization(() => currentUser(provider), group, () => partners(provider)));
        services.TryAddSingleton<IPartnerIssuerSettings>(provider => new InstancePartnerIssuers(configuration, () => currentUser(provider)));
        return services;
    }

    /// <summary>
    /// The channel by which the entry point reaches the provider of a partner company (FR-603): its discovery, its keys, its
    /// tokens. An administrator types the address of the issuer, and the issuer itself names the others: the channel reaches
    /// public addresses by <c>https</c> alone (<see cref="PublicNetworkChannel"/>), unless the company is seeded by the
    /// settings of the platform or the instance is a test one (<c>foundry.partner-issuers.test-network</c>).
    /// </summary>
    public static HttpMessageHandler PartnerChannelOf(IConfiguration configuration, PartnerDeclaration partner)
    {
        ArgumentNullException.ThrowIfNull(partner);
        return IsOnTestNetwork(configuration, partner) ? new SocketsHttpHandler { AllowAutoRedirect = false } : PublicNetworkChannel.Create();
    }

    /// <summary>Whether the provider of this company may be reached by <c>http</c>, on a private network.</summary>
    public static bool IsOnTestNetwork(IConfiguration configuration, PartnerDeclaration partner)
    {
        ArgumentNullException.ThrowIfNull(partner);
        return partner.IsSeeded || InstancePartnerIssuers.AllowsTestNetwork(configuration);
    }
}
