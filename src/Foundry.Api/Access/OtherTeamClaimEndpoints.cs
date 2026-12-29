using Foundry.Api.Shared;
using Foundry.Api.Security;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;

namespace Foundry.Api.Access;

/// <summary>
/// The claims a person of another team validates (A4.6, A4.7, A4.8). <c>GET /api/api-claims</c>: those of the other teams, with the API, the
/// team space and the date alone, and what keeps the caller from validating each; empty for who may be asked nothing. <c>POST …/{id}/validation</c>
/// gives the API to the space of the claim and answers the claims left. <c>GET /api/admin/api-claim-validation</c>: whether another team may
/// validate, and who decided it, for the administrators of the instance; <c>PATCH</c> of the same path, body <c>{ "active": false }</c>, changes
/// it and answers the same; both give the version of what holds (<see cref="SettingTag"/>). Refusing a claim stays under <c>/api/admin/api-claims</c> (<see cref="ApiClaimEndpoints"/>).
/// </summary>
internal static class OtherTeamClaimEndpoints
{
    public static RouteGroupBuilder MapOtherTeamClaims(this RouteGroupBuilder api)
    {
        var claims = api.MapGroup("/api-claims");
        claims.MapGet("", async (Paging paging, ListOtherTeamClaimsUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(new ListOtherTeamClaimsQuery(), cancellationToken), answer => answer.Claims, (answer, rows) => answer with { Claims = rows }));
        claims.MapPost("/{id}/validation", async (string id, HttpContext context, ValidateOtherTeamClaimUseCase validate, ListOtherTeamClaimsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await validate.HandleAsync(new ValidateOtherTeamClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), ApiClaimEndpoints.ClaimOf(id)), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListOtherTeamClaimsQuery(), context.RequestAborted);
        });

        var validation = api.MapAdministration().MapGroup("/api-claim-validation");
        validation.MapGet("", async (Paging paging, HttpContext context, ReadOtherTeamValidationUseCase read) =>
            paging.Of(await ReadAsync(context, read), answer => answer.Decisions, (answer, rows) => answer with { Decisions = rows }));
        validation.MapPatch("", async (OtherTeamValidationBody? body, HttpContext context, DecideOtherTeamValidationUseCase decide, ReadOtherTeamValidationUseCase read, IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(new DecideOtherTeamValidationCommand(new OtherTeamValidationDecisionId(Guid.NewGuid()), body?.Active, SettingTag.ReadBy(context.Request)),
                lifetime.ApplicationStopping);
            return await ReadAsync(context, read);
        });
        return api;
    }

    private static async Task<OtherTeamValidationViewModel> ReadAsync(HttpContext context, ReadOtherTeamValidationUseCase read)
    {
        var held = await read.HandleAsync(context.RequestAborted);
        SettingTag.Give(context, held.Version);
        return held;
    }
}

/// <summary>Whether a person of another team may validate a claim; none leaves what holds.</summary>
internal sealed record OtherTeamValidationBody(bool? Active);
