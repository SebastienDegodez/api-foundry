using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The recette address of an API on its page (FR-502), signed in, no team space asked: the use cases read the teams of the
/// user. <c>GET /api/portal/apis/{name}/recette</c>: the address in force, <c>null</c> when none is declared, the owner team the
/// caller manages the API for, who may change it, and the journal of its decisions, the most recent first; the page of the API and
/// <c>foundry call --target recette</c> read it, and no other view of the API holds it. <c>PUT …/recette</c>, body
/// <c>{ "address": "https://…" }</c>, declares or changes it, <c>DELETE …/recette</c> withdraws it, each for the owner team, by
/// the name of the person, answering the address as it now is; refused with <c>MalformedRequest</c> (400),
/// <c>ApiManagementMissing</c> (403, a member of the owner team without « API: Manage »), <c>RecetteReservedToOwnerTeam</c> (403) and <c>RecetteAddressRefused</c> (422). Foundry never calls the address.
/// </summary>
internal static class RecetteEndpoints
{
    public static RouteGroupBuilder MapRecette(this RouteGroupBuilder api)
    {
        var recette = api.MapGroup("/portal/apis/{name}/recette");
        recette.MapGet("", async (string name, Paging paging, ReadApiRecetteUseCase read, CancellationToken cancellationToken) =>
            paging.Of(await read.HandleAsync(new ReadApiRecetteQuery(new ApiName(name)), cancellationToken), answer => answer.Decisions, (answer, rows) => answer with { Decisions = rows }));
        recette.MapPut("", async (string name, RecetteBody? body, HttpContext context, DecideApiRecetteUseCase decide, ReadApiRecetteUseCase read, IHostApplicationLifetime lifetime) =>
            await DecidedAsync(name, body?.Address ?? throw new MalformedRequestException("address"), context, decide, read, lifetime)).OfAnApiSeen();
        recette.MapDelete("", async (string name, HttpContext context, DecideApiRecetteUseCase decide, ReadApiRecetteUseCase read, IHostApplicationLifetime lifetime) =>
            await DecidedAsync(name, null, context, decide, read, lifetime)).OfAnApiSeen();
        return api;
    }

    private static async Task<ApiRecetteViewModel> DecidedAsync(
        string name, string? address, HttpContext context, DecideApiRecetteUseCase decide, ReadApiRecetteUseCase read, IHostApplicationLifetime lifetime)
    {
        await decide.HandleAsync(new DecideApiRecetteCommand(
            new RecetteDecisionId(Guid.NewGuid()), new ApiName(name), address, CallerName.Of(context).Name), lifetime.ApplicationStopping);
        return await read.HandleAsync(new ReadApiRecetteQuery(new ApiName(name)), context.RequestAborted);
    }
}

/// <summary>The body of a declaration: the address of the recette, as it is typed.</summary>
internal sealed record RecetteBody(string? Address);
