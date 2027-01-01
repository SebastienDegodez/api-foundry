using Foundry.Api.Access;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The APIs deleted from the catalogue of Foundry (A2.9, principle 7), for an administrator of the instance alone, as the use cases decide
/// (<c>NotAnAdministrator</c>, 403, whatever is asked). <c>GET /api/admin/deleted-apis</c>: the APIs that may be deleted, those deleted and
/// the journal, the most recent first. <c>POST</c> of the same path, body <c>{ "api": "api-legacy", "confirmed": ["lumen-bank"] }</c>,
/// deletes one; <c>DELETE</c>, with <c>api</c> and each <c>confirmed=lumen-bank</c> in the query, restores it. Either is
/// refused (409) with the names of the partner companies that lose the API, or see it again, until <c>confirmed</c> gives the slug of each.
/// Both answer the list as it now is.
/// </summary>
internal static class ApiDeletionEndpoints
{
    public static RouteGroupBuilder MapApiDeletions(this RouteGroupBuilder api)
    {
        var deleted = api.MapAdministration().MapGroup("/deleted-apis");
        deleted.MapGet("", async (ListDeletedApisUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(new ListDeletedApisQuery(), cancellationToken));
        deleted.MapPost("", async (ApiDeletionBody? body, HttpContext context, DeleteApiUseCase delete, ListDeletedApisUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await delete.HandleAsync(new DeleteApiCommand(NewId(), MalformedRequestException.Required(body?.Api, "api"), ToldIn(body?.Confirmed), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListDeletedApisQuery(), context.RequestAborted);
        });
        deleted.MapDelete("", async (string? api, string[]? confirmed, [FromBody] ConfirmedBody? body, HttpContext context, RestoreApiUseCase restore, ListDeletedApisUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await restore.HandleAsync(new RestoreApiCommand(NewId(), api, ToldIn(ConfirmedBody.Of(confirmed, body)), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListDeletedApisQuery(), context.RequestAborted);
        });
        return api;
    }

    private static ApiDeletionDecisionId NewId() => new(Guid.NewGuid());

    private static IReadOnlyCollection<string> ToldIn(IReadOnlyList<string?>? confirmed) => [.. (confirmed ?? []).OfType<string>()];
}

/// <summary>The body of an API deleted: its name, and the slugs of the partner companies the person read that lose it.</summary>
internal sealed record ApiDeletionBody(string? Api, IReadOnlyList<string?>? Confirmed);
