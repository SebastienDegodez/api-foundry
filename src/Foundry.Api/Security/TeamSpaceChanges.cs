using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// The first barrier of the readers (A2.2): a request that writes (<c>POST</c>, <c>PUT</c>, <c>DELETE</c>, <c>PATCH</c>) is refused
/// when the caller only reads the team space it works in, whatever the route, with the same check the use cases make
/// (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>). A route that leaves the working team space as it is says so
/// (<see cref="LeavesTheWorkingSpace{T}"/>); one that changes what the team space holds about one API lets through a reader who was given
/// an API of it (<see cref="ChangesOneApi{T}"/>), whose use case knows which; a route that says nothing is refused to readers.
/// </summary>
internal static class TeamSpaceChanges
{
    /// <summary>
    /// This route leaves the team space the caller works in as it is: it only reads, it changes the instance (the
    /// Administration), or its use case decides from the team that owns the API, among <see cref="IUserAuthorization.ChangeableTeamSpaces()"/>.
    /// </summary>
    public static T LeavesTheWorkingSpace<T>(this T route)
        where T : IEndpointConventionBuilder => route.WithMetadata(WorkingSpaceLeftAsItIs.Instance);

    /// <summary>
    /// This route changes what the team space holds about one API, and its use case checks the right on that very API
    /// (<see cref="IUserAuthorization.RequireChange(TeamSpaceId, ApiName)"/>).
    /// </summary>
    public static T ChangesOneApi<T>(this T route)
        where T : IEndpointConventionBuilder => route.WithMetadata(OneApiChanged.Instance);

    public static RouteGroupBuilder RefuseChangesByReaders(this RouteGroupBuilder api) =>
        api.AddEndpointFilter(async (invocation, next) =>
        {
            var context = invocation.HttpContext;
            if (Changes(context) && context.RequestServices.GetRequiredService<CallerTeamSpace>().WorkingIn(context) is { } space)
            {
                RequireChange(context, space);
            }

            return await next(invocation);
        });

    private static void RequireChange(HttpContext context, TeamSpaceId space)
    {
        var authorization = context.RequestServices.GetRequiredService<IUserAuthorization>();
        if (context.GetEndpoint()?.Metadata.GetMetadata<OneApiChanged>() is null)
        {
            authorization.RequireChange(space);
        }
        else
        {
            authorization.RequireChangeOfAnApi(space);
        }
    }

    private static bool Changes(HttpContext context) =>
        !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
        && context.GetEndpoint()?.Metadata.GetMetadata<WorkingSpaceLeftAsItIs>() is null;

    private sealed class OneApiChanged
    {
        public static readonly OneApiChanged Instance = new();
    }

    private sealed class WorkingSpaceLeftAsItIs
    {
        public static readonly WorkingSpaceLeftAsItIs Instance = new();
    }
}
