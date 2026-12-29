using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Access;

/// <summary>
/// Asking to join a team space (A2.10, A2.11). <c>GET /api/my-join-requests</c>: the spaces the person signed in to the web page may ask to join, with their
/// names alone, and where their last request for each stands. <c>POST</c> of the same path, body <c>{ "space": "paiements" }</c>, asks;
/// <c>DELETE …/{id}</c> takes the request back. <c>GET /api/admin/join-requests</c>: the requests that wait for an answer of the caller;
/// <c>POST …/{id}/acceptance</c>, body <c>{ "role": "contributor" }</c> or none for the role proposed, gives the role, and <c>POST …/{id}/refusal</c>
/// refuses. Each command answers its list as it now is. A request that waits for no answer of the caller, whatever the reason, is refused
/// with <c>JoinRequestNotWaiting</c> (404), so that one of another space is not told.
/// </summary>
internal static class JoinRequestEndpoints
{
    public static RouteGroupBuilder MapJoinRequests(this RouteGroupBuilder api)
    {
        MapMine(api.MapGroup("/my-join-requests"));
        MapAnswers(api.MapGroup("/admin/join-requests"));
        return api;
    }

    private static void MapMine(RouteGroupBuilder mine)
    {
        mine.MapGet("", async (Paging paging, ListJoinableSpacesUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(cancellationToken), answer => answer.Spaces, (answer, rows) => answer with { Spaces = rows }));
        mine.MapPost("", async (JoinRequestBody? body, HttpContext context, AskToJoinUseCase ask, ListJoinableSpacesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await ask.HandleAsync(new AskToJoinCommand(new JoinRequestId(Guid.NewGuid()), AccessRequests.SpaceOf(body?.Space ?? string.Empty)), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        mine.MapDelete("/{id}", async (string id, HttpContext context, WithdrawJoinRequestUseCase withdraw, ListJoinableSpacesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await withdraw.HandleAsync(new WithdrawJoinRequestCommand(RequestOf(id)), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
    }

    private static void MapAnswers(RouteGroupBuilder answers)
    {
        answers.MapGet("", async (Paging paging, ListJoinRequestsUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(cancellationToken), answer => answer.Requests, (answer, rows) => answer with { Requests = rows }));
        answers.MapPost("/{id}/acceptance", async (string id, JoinAcceptanceBody? body, HttpContext context, AcceptJoinRequestUseCase accept, ListJoinRequestsUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            var role = body?.Role is { } asked ? AccessRequests.RoleOf(asked) : (SpaceRole?)null;
            await accept.HandleAsync(new AcceptJoinRequestCommand(new RoleDecisionId(Guid.NewGuid()), RequestOf(id), role, CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        answers.MapPost("/{id}/refusal", async (string id, HttpContext context, RefuseJoinRequestUseCase refuse, ListJoinRequestsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await refuse.HandleAsync(new RefuseJoinRequestCommand(RequestOf(id), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
    }

    /// <summary>What is no identifier waits for no answer either.</summary>
    private static JoinRequestId RequestOf(string id) => Guid.TryParse(id, out var read) ? new JoinRequestId(read) : throw new JoinRequestNotWaitingException();
}

/// <summary>The body of a request to join: the identifier of the team space.</summary>
internal sealed record JoinRequestBody(string? Space);

/// <summary>The body of an acceptance: <c>reader</c>, <c>contributor</c> or <c>administrator</c>; the role proposed when it names none.</summary>
internal sealed record JoinAcceptanceBody(string? Role);
