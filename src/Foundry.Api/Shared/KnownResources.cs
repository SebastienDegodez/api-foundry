using Foundry.Api.Access;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Shared;

/// <summary>
/// The routes about something their path names answer 404 when it does not exist, before the use case of the route runs:
/// <c>ApiNotInCatalogue</c> for an API the caller does not see (<see cref="CheckApiSeenUseCase"/>), <c>SpaceUnknown</c> for a team space
/// (<see cref="CheckSpaceKnownUseCase"/>). For the routes whose use case does not already tell it, but two that
/// answer without it on purpose: an authorised pipeline is withdrawn even once the API is gone, and a pipeline that asks for a contract learns
/// nothing of what exists.
/// </summary>
internal static class KnownResources
{
    /// <summary>The API is the <c>{name}</c> of the path.</summary>
    internal static TBuilder OfAnApiSeen<TBuilder>(this TBuilder routes) where TBuilder : IEndpointConventionBuilder =>
        routes.AddEndpointFilter(async (invocation, next) =>
        {
            var context = invocation.HttpContext;
            await context.RequestServices.GetRequiredService<CheckApiSeenUseCase>()
                .HandleAsync(new CheckApiSeenQuery(new ApiName(Named(context, "name"))), context.RequestAborted);
            return await next(invocation);
        });

    /// <summary>The team space is the <c>{space}</c> of the path.</summary>
    internal static TBuilder OfASpaceKnown<TBuilder>(this TBuilder routes) where TBuilder : IEndpointConventionBuilder =>
        routes.AddEndpointFilter(async (invocation, next) =>
        {
            var context = invocation.HttpContext;
            await context.RequestServices.GetRequiredService<CheckSpaceKnownUseCase>()
                .HandleAsync(new CheckSpaceKnownQuery(AccessRequests.SpaceOf(Named(context, "space"))), context.RequestAborted);
            return await next(invocation);
        });

    private static string Named(HttpContext context, string segment) => (string)context.GetRouteValue(segment)!;
}
