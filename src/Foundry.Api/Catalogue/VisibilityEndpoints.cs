using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The visibility of an API on its page (A5.2, principle 7), signed in, no team space asked: the use cases read the teams of
/// the user. <c>GET /api/portal/apis/{name}/visibility</c>: the level in force, the owner team of the caller that may change it,
/// and the journal of its decisions, the most recent first. <c>PUT …/visibility</c>, body <c>{ "visibility": "public" }</c>
/// (<c>public</c>, <c>internal</c> or <c>private</c>), chooses it for the owner team, by the name of the person, writes the
/// « public » view again at once, so that the decision is read without signing in, and answers
/// the visibility as it now is; refused with <c>MalformedRequest</c> (400), <c>ApiManagementMissing</c> (403, a member of the owner team without « API: Manage »),
/// <c>VisibilityReservedToOwnerTeam</c> (403) and
/// <c>NotAnAdministrator</c> (403, making it public).
/// </summary>
internal static class VisibilityEndpoints
{
    public static RouteGroupBuilder MapVisibility(this RouteGroupBuilder api)
    {
        var visibility = api.MapGroup("/portal/apis/{name}/visibility");
        visibility.MapGet("", async (string name, Paging paging, ReadApiVisibilityUseCase read, CancellationToken cancellationToken) =>
            paging.Of(await read.HandleAsync(new ReadApiVisibilityQuery(new ApiName(name)), cancellationToken), answer => answer.Decisions, (answer, rows) => answer with { Decisions = rows }));
        visibility.MapPut("", async (string name, VisibilityBody? body, HttpContext context, ChooseApiVisibilityUseCase choose,
            ProjectPublicCatalogueUseCase publish, ReadApiVisibilityUseCase read, IHostApplicationLifetime lifetime) =>
        {
            await choose.HandleAsync(new ChooseApiVisibilityCommand(
                new VisibilityDecisionId(Guid.NewGuid()), new ApiName(name), VisibilityOf(body), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            await publish.HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), lifetime.ApplicationStopping);
            return await read.HandleAsync(new ReadApiVisibilityQuery(new ApiName(name)), context.RequestAborted);
        }).OfAnApiSeen();
        return api;
    }

    /// <summary>The visibility chosen: refused when it is missing or none of <c>public</c>, <c>internal</c> and <c>private</c>.</summary>
    private static ApiVisibility VisibilityOf(VisibilityBody? body) => body?.Visibility switch
    {
        "public" => ApiVisibility.Public,
        "internal" => ApiVisibility.Internal,
        "private" => ApiVisibility.Private,
        _ => throw new MalformedRequestException("visibility"),
    };
}

/// <summary>The body of a choice of visibility: <c>public</c>, <c>internal</c> or <c>private</c>.</summary>
internal sealed record VisibilityBody(string? Visibility);
