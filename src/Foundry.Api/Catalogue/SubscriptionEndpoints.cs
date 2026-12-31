using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The subscriptions of the teams to an API (EP-003-S07, FR-303, NFR-03), in the team space of the caller:
/// <c>GET /api/portal/apis/{name}/subscriptions</c>, beside each operation its comparisons change the teams subscribed
/// that the traffic does not show, dated, and the services seen whose team is subscribed, then the subscriptions of the
/// caller's team; <c>POST</c> with <c>{ "operation": "refunds.create" }</c>, or no operation for the whole API, declares the
/// subscription of the caller's team; <c>DELETE …?operation=</c> withdraws it, once the API is gone too. Both answer the subscriptions as
/// <c>GET</c> does, and ask it first, so that what the caller may not read keeps nothing (A4.2); a name blank, too long or holding a control character is a 400 naming <c>operation</c>.
/// </summary>
internal static class SubscriptionEndpoints
{
    public static RouteGroupBuilder MapSubscriptions(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/subscriptions", async (string name, HttpContext context, CallerTeamSpace caller, ReadApiSubscriptionsUseCase read, CancellationToken cancellationToken) =>
            ApiSubscriptionsView.Of(await read.HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(name), caller.Of(context)), cancellationToken))).OfAnApiSeen();
        api.MapPost("/portal/apis/{name}/subscriptions", async (string name, SubscriptionInput? input, HttpContext context, CallerTeamSpace caller, DeclareSubscriptionUseCase declare,
            ReadApiSubscriptionsUseCase read, IHostApplicationLifetime lifetime) =>
        {
            var teamSpace = caller.Of(context);
            await read.HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(name), teamSpace), context.RequestAborted);
            await declare.HandleAsync(new DeclareSubscriptionCommand(teamSpace, Subject(name, input?.Operation)), lifetime.ApplicationStopping);
            return ApiSubscriptionsView.Of(await read.HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(name), teamSpace), context.RequestAborted));
        }).OfAnApiSeen();
        // At any time, an API that is gone or no longer seen included: the use case that checks it knows the subscriptions of the team.
        api.MapDelete("/portal/apis/{name}/subscriptions", async (string name, string? operation, HttpContext context, CallerTeamSpace caller, CheckApiFollowedUseCase followed,
            WithdrawSubscriptionUseCase withdraw, ReadApiSubscriptionsUseCase read, IHostApplicationLifetime lifetime) =>
        {
            var teamSpace = caller.Of(context);
            await read.HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(name), teamSpace), context.RequestAborted);
            await followed.HandleAsync(new CheckApiFollowedQuery(new ApiName(name), teamSpace), context.RequestAborted);
            await withdraw.HandleAsync(new WithdrawSubscriptionCommand(teamSpace, Subject(name, operation)), lifetime.ApplicationStopping);
            return ApiSubscriptionsView.Of(await read.HandleAsync(new ReadApiSubscriptionsQuery(new ApiName(name), teamSpace), context.RequestAborted));
        });
        return api;
    }

    /// <summary>The subject the request names; a 400 naming <c>operation</c> when it is no subject.</summary>
    private static SubscriptionSubject Subject(string api, string? operation) =>
        SubscriptionSubject.Named(api, operation) ?? throw new MalformedRequestException("operation");
}

/// <summary>The body of a declaration: the operation subscribed to, none for the whole API.</summary>
internal sealed record SubscriptionInput(string? Operation);

/// <summary>The subscriptions of an API as JSON (FR-303): names and dates only.</summary>
internal sealed record ApiSubscriptionsView(IReadOnlyList<OperationSubscribersView> Operations, IReadOnlyList<TeamSubscriptionView> Mine)
{
    public static ApiSubscriptionsView Of(ApiSubscriptionsViewModel subscriptions) =>
        new([.. subscriptions.Operations.Select(operation => new OperationSubscribersView(operation.Key,
                [.. operation.Declared.Select(declared => new DeclaredConsumerView(declared.Team, declared.DeclaredAt))], operation.Subscribed))],
            [.. subscriptions.Mine.Select(mine => new TeamSubscriptionView(mine.Operation, mine.DeclaredAt))]);
}

/// <summary>The consumers by declaration of one operation, as JSON.</summary>
internal sealed record OperationSubscribersView(string Key, IReadOnlyList<DeclaredConsumerView> Declared, IReadOnlyList<string> Subscribed);

/// <summary>A team subscribed by declaration, as JSON.</summary>
internal sealed record DeclaredConsumerView(string Team, DateTimeOffset DeclaredAt);

/// <summary>A subscription of the caller's team, as JSON.</summary>
internal sealed record TeamSubscriptionView(string? Operation, DateTimeOffset DeclaredAt);
