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
/// <c>foundry-admins</c>) names the administrators' group.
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
        services.TryAddSingleton<IUserAuthorization>(provider => new ClaimsUserAuthorization(() => currentUser(provider), group));
        return services;
    }
}
