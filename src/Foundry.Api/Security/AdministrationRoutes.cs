using Foundry.Application.Shared;

namespace Foundry.Api.Security;

/// <summary>
/// The routes of the Administration screen (E4.5): refused early to a user who does not administer the instance, with the
/// same check the use case makes (<see cref="IUserAuthorization.RequireAdministrator"/>), so that the rule lives in one place.
/// The route filter is a first barrier, never the only one.
/// </summary>
internal static class AdministrationRoutes
{
    public static RouteGroupBuilder MapAdministration(this RouteGroupBuilder api) =>
        api.MapGroup("/admin").AddEndpointFilter(async (invocation, next) =>
        {
            invocation.HttpContext.RequestServices.GetRequiredService<IUserAuthorization>().RequireAdministrator();
            return await next(invocation);
        }).LeavesTheWorkingSpace();
}
