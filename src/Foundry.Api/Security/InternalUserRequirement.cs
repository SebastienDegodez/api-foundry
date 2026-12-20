using Foundry.Application.Shared;
using Microsoft.AspNetCore.Authorization;

namespace Foundry.Api.Security;

/// <summary>
/// The requirement of every route but the « Portail partenaires »: the caller is an internal person (FR-603, NFR-07). The
/// route filters, never instead of the use case: it asks the same port the use cases ask (src/AGENTS.md section 11).
/// </summary>
internal sealed class InternalUserRequirement : IAuthorizationRequirement;

/// <summary>Meets <see cref="InternalUserRequirement"/> for an identity <see cref="IUserAuthorization.RequireInternalUser"/> does not refuse.</summary>
internal sealed class InternalUserHandler(IUserAuthorization authorization) : AuthorizationHandler<InternalUserRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, InternalUserRequirement requirement)
    {
        try
        {
            authorization.RequireInternalUser();
            context.Succeed(requirement);
        }
        catch (NotAnInternalUserException)
        {
            context.Fail();
        }

        return Task.CompletedTask;
    }
}
