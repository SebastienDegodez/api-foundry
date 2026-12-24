using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>The rights of a user, as the instance reads them from an identity (UserAuthorizationModule).</summary>
internal static class Users
{
    /// <summary>A signed-in user of no team space, who does not administer the instance.</summary>
    public static IUserAuthorization Anonymous() =>
        new ServiceCollection().AddUserAuthorizationModule(new ConfigurationBuilder().Build(), _ => new ClaimsPrincipal(new ClaimsIdentity()), _ => PartnerCompanies.None, _ => Domain.Access.InstanceRights.Undecided)
            .BuildServiceProvider().GetRequiredService<IUserAuthorization>();
}
