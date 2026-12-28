using Foundry.Api.Security;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Access;

/// <summary>
/// The repositories of a team space (A2.8, principle 7), for an administrator of the instance alone, as the use cases decide
/// (<c>NotAnAdministrator</c>, 403, whatever is asked). <c>GET /api/admin/team-spaces/{space}/repositories</c>: those it holds, the
/// settings of the instance told apart, and the journal, the most recent first. <c>PUT</c> of the same path, body
/// <c>{ "forge": "github", "repository": "acme/payments-api", "confirmed": ["checkout"] }</c>, attaches one: one that other spaces
/// own is refused (409) with their names until <c>confirmed</c> gives them all. <c>DELETE</c>, with <c>forge</c> and
/// <c>repository</c> in the query, detaches one: one that would leave without owner an API partner companies read is refused (409) until
/// <c>confirmed</c>, in the query, gives each <c>company:api</c> of the refusal (A4.2). Both answer the repositories as they now are.
/// </summary>
internal static class SpaceRepositoryEndpoints
{
    public static RouteGroupBuilder MapSpaceRepositories(this RouteGroupBuilder api)
    {
        var repositories = api.MapGroup("/admin/team-spaces/{space}/repositories");
        repositories.MapGet("", async (string space, ListSpaceRepositoriesUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListSpaceRepositoriesQuery(space), cancellationToken));
        repositories.MapPut("", async (string space, SpaceRepositoryBody? body, HttpContext context, AttachRepositoryUseCase attach, ListSpaceRepositoriesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await attach.HandleAsync(
                new AttachRepositoryCommand(NewId(), new TypedRepository(space, body?.Forge, body?.Repository), ConfirmedIn(body), CallerName.Of(context).Name),
                lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListSpaceRepositoriesQuery(space), context.RequestAborted);
        });
        repositories.MapDelete("", async (string space, string? forge, string? repository, string[]? confirmed, [FromBody] ConfirmedBody? body, HttpContext context,
            [AsParameters] DetachmentUseCases use, IHostApplicationLifetime lifetime) =>
        {
            await use.Detach.HandleAsync(
                new DetachRepositoryCommand(NewId(), new TypedRepository(space, forge, repository), new LossesRead([.. ConfirmedBody.Of(confirmed, body).OfType<string>()]), CallerName.Of(context).Name),
                lifetime.ApplicationStopping);
            return await use.List.HandleAsync(new ListSpaceRepositoriesQuery(space), context.RequestAborted);
        });
        return api;
    }

    private static RepositoryDecisionId NewId() => new(Guid.NewGuid());

    /// <summary>The spaces the person says they read; a text that names none confirms nothing.</summary>
    private static ConfirmedSpaces ConfirmedIn(SpaceRepositoryBody? body) =>
        new([.. (body?.Confirmed ?? []).Where(TeamSpaceId.IsTeamSpace).Select(space => new TeamSpaceId(space!))]);
}

/// <summary>The use cases the detachment of a repository goes through, bound together to keep the endpoint's parameters few.</summary>
internal sealed record DetachmentUseCases(DetachRepositoryUseCase Detach, ListSpaceRepositoriesUseCase List);

/// <summary>The body of a repository attached: its forge, its name, and the other team spaces the person read it belongs to.</summary>
internal sealed record SpaceRepositoryBody(string? Forge, string? Repository, IReadOnlyList<string?>? Confirmed);
