using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Api.Access;

/// <summary>
/// Claiming an API without owner (A4.4, A4.5). <c>GET /api/my-api-claims?api=api-stock</c>: how the last claim of the working team space on this
/// API stands, and whether the caller may claim it or take the claim back; <c>POST</c> of the same path, body <c>{ "api": "api-stock" }</c>,
/// claims it, and <c>DELETE …/{id}?api=api-stock</c> takes the claim back;
/// <c>GET …/closed?api=api-stock</c>: the claims on it that closed with an archived team space of the caller (A2.2). <c>GET /api/admin/api-claims</c>: the claims that wait for an
/// administrator of the instance; <c>POST …/{id}/validation</c>, body <c>{ "confirmed": ["lumen-bank"] }</c> or none, gives the API to the space,
/// and is refused (409) with the names of the partner companies it is open to until <c>confirmed</c> gives the slug of each;
/// <c>POST …/{id}/refusal</c> refuses. Each command answers what the reading of its side now is. A claim that waits for no answer of the
/// caller, whatever the reason, is refused with <c>ApiClaimNotWaiting</c> (404).
/// </summary>
internal static class ApiClaimEndpoints
{
    public static RouteGroupBuilder MapApiClaims(this RouteGroupBuilder api)
    {
        MapMine(api.MapGroup("/my-api-claims"));
        MapAnswers(api.MapGroup("/admin/api-claims"));
        return api;
    }

    private static void MapMine(RouteGroupBuilder mine)
    {
        mine.MapGet("", async (string? api, HttpContext context, CallerTeamSpace spaces, RetrieveApiClaimUseCase retrieve, CancellationToken cancellationToken) =>
            await retrieve.HandleAsync(new RetrieveApiClaimQuery(spaces.Of(context), Named(MalformedRequestException.Required(api, "api"))), cancellationToken));
        mine.MapGet("/closed", async (string? api, Paging paging, ListClosedApiClaimsUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(new ListClosedApiClaimsQuery(Named(MalformedRequestException.Required(api, "api"))), cancellationToken), answer => answer.Claims, (answer, rows) => answer with { Claims = rows }));
        mine.MapPost("", async (ApiClaimBody? body, HttpContext context, CallerTeamSpace spaces, ClaimApiUseCase claim, RetrieveApiClaimUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var (space, api) = (spaces.Of(context), Named(body?.Api));
            await claim.HandleAsync(new ClaimApiCommand(new ApiClaimId(Guid.NewGuid()), space, api), lifetime.ApplicationStopping);
            return await retrieve.HandleAsync(new RetrieveApiClaimQuery(space, api), context.RequestAborted);
        });
        mine.MapDelete("/{id}", async (string id, string? api, HttpContext context, CallerTeamSpace spaces, WithdrawApiClaimUseCase withdraw, RetrieveApiClaimUseCase retrieve,
            IHostApplicationLifetime lifetime) =>
        {
            var query = new RetrieveApiClaimQuery(spaces.Of(context), Named(api));
            await withdraw.HandleAsync(new WithdrawApiClaimCommand(ClaimOf(id)), lifetime.ApplicationStopping);
            return await retrieve.HandleAsync(query, context.RequestAborted);
        });
    }

    private static void MapAnswers(RouteGroupBuilder answers)
    {
        answers.MapGet("", async (Paging paging, ListApiClaimsUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(new ListApiClaimsQuery(), cancellationToken), answer => answer.Claims, (answer, rows) => answer with { Claims = rows }));
        answers.MapPost("/{id}/validation", async (string id, ConfirmedBody? body, HttpContext context, ValidateApiClaimUseCase validate, ListApiClaimsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await validate.HandleAsync(new ValidateApiClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), ClaimOf(id), new PartnersRead([.. (body?.Confirmed ?? []).OfType<string>()])),
                lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiClaimsQuery(), context.RequestAborted);
        });
        answers.MapPost("/{id}/refusal", async (string id, HttpContext context, RefuseApiClaimUseCase refuse, ListApiClaimsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await refuse.HandleAsync(new RefuseApiClaimCommand(ClaimOf(id)), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiClaimsQuery(), context.RequestAborted);
        });
    }

    /// <summary>No name is the name of no API.</summary>
    private static ApiName Named(string? api) => new(api ?? string.Empty);

    /// <summary>What is no identifier waits for no answer either, whoever asks: the use case refuses it once it has checked who they are.</summary>
    internal static ApiClaimId ClaimOf(string id) => new(Guid.TryParse(id, out var read) ? read : Guid.Empty);
}

/// <summary>The body of a claim: the name of the API.</summary>
internal sealed record ApiClaimBody(string? Api);
