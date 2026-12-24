using Foundry.Application.Shared;

namespace Foundry.Api.Security;

/// <summary>
/// The first barrier of the readers (A2.2): a request that writes (<c>POST</c>, <c>PUT</c>, <c>DELETE</c>, <c>PATCH</c>) is refused
/// when the caller only reads the team space it works in, whatever the route, with the same check the use cases make
/// (<see cref="IUserAuthorization.RequireChange"/>). A route that leaves the working team space as it is says so
/// (<see cref="LeavesTheWorkingSpace{T}"/>); a route that says nothing is refused to readers.
/// </summary>
internal static class TeamSpaceChanges
{
    /// <summary>
    /// This route leaves the team space the caller works in as it is: it only reads, it changes the instance (the
    /// Administration), or its use case decides from the team that owns the API, among <see cref="IUserAuthorization.ChangeableTeamSpaces"/>.
    /// </summary>
    public static T LeavesTheWorkingSpace<T>(this T route)
        where T : IEndpointConventionBuilder => route.WithMetadata(WorkingSpaceLeftAsItIs.Instance);

    public static RouteGroupBuilder RefuseChangesByReaders(this RouteGroupBuilder api) =>
        api.AddEndpointFilter(async (invocation, next) =>
        {
            var context = invocation.HttpContext;
            if (Changes(context) && context.RequestServices.GetRequiredService<CallerTeamSpace>().WorkingIn(context) is { } space)
            {
                context.RequestServices.GetRequiredService<IUserAuthorization>().RequireChange(space);
            }

            return await next(invocation);
        });

    private static bool Changes(HttpContext context) =>
        !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
        && context.GetEndpoint()?.Metadata.GetMetadata<WorkingSpaceLeftAsItIs>() is null;

    private sealed class WorkingSpaceLeftAsItIs
    {
        public static readonly WorkingSpaceLeftAsItIs Instance = new();
    }
}
