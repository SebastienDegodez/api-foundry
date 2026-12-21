using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// Composition of the user's rights (<see cref="IUserAuthorization"/>): the entry point gives how to find the current user
/// (the identity of the HTTP request), the setting <c>foundry.admin.group</c> (<c>FOUNDRY_ADMIN_GROUP</c>, default
/// <c>foundry-admins</c>) names the administrators' group, and the partner companies seeded (<c>foundry.partners</c>, FR-603)
/// name the federated issuers whose identities are partners'.
/// </summary>
public static class UserAuthorizationModule
{
    /// <summary>The setting naming the OIDC group of the instance's administrators.</summary>
    public const string AdministratorsGroupSetting = "foundry.admin.group";

    private const string DefaultAdministratorsGroup = "foundry-admins";

    public static IServiceCollection AddUserAuthorizationModule(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser)
    {
        var group = FoundrySettings.Text(configuration, AdministratorsGroupSetting) is { Length: > 0 } named ? named : DefaultAdministratorsGroup;
        var issuers = SeededPartners.Of(configuration).ToDictionary(partner => partner.Issuer, partner => partner.Company.Id, StringComparer.Ordinal);
        services.TryAddSingleton<IUserAuthorization>(provider => new ClaimsUserAuthorization(() => currentUser(provider), group, issuers));
        return services;
    }

    /// <summary>
    /// The OIDC issuers that federate the identities of the partner companies seeded (FR-603), each distinct from the
    /// internal issuer: the entry point accepts their tokens beside those of the internal issuer. A setting that cannot be
    /// read stops the start.
    /// </summary>
    public static IReadOnlyList<string> PartnerIssuersOf(IConfiguration configuration) =>
        [.. SeededPartners.Of(configuration).Select(partner => partner.Issuer)];
}
