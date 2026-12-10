using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue of the portal (FR-101, FR-102, NFR-03): <c>GET /api/portal/catalogue?scope=all|mine|common&amp;protocol=</c>,
/// signed in, no team space asked. <c>scope</c> is « Toutes » (<c>all</c>, the default), « Mes API » (<c>mine</c>: every
/// team of the caller's identity, never the administrators' group) or « Communes » (<c>common</c>); any other value is a
/// bare 400. <c>protocol</c> keeps the APIs served with it; none, every protocol. It reads what the last pass of the
/// projection kept, never Microcks.
/// </summary>
internal static class CatalogueEndpoints
{
    public static RouteGroupBuilder MapCatalogue(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/catalogue", (string? scope, string? protocol, HttpContext context, CallerTeamSpace caller, ReadCatalogueUseCase read) =>
            CatalogueView.Of(read.Handle(new ReadCatalogueQuery(new CatalogueFilter(ScopeOf(scope, () => caller.TeamsOf(context.User)), ProtocolOf(protocol))))));
        return api;
    }

    /// <summary>The scope the request names, <c>all</c> when it names none; the teams of the caller read only for <c>mine</c>.</summary>
    private static CatalogueScope ScopeOf(string? scope, Func<IReadOnlyList<TeamSpaceId>> teams) => scope switch
    {
        null or "" or "all" => CatalogueScope.All,
        "mine" => CatalogueScope.Mine(teams()),
        "common" => CatalogueScope.Common,
        _ => throw new MalformedRequestException("scope is all, mine or common"),
    };

    private static ApiProtocol? ProtocolOf(string? protocol) => string.IsNullOrWhiteSpace(protocol) ? null : new ApiProtocol(protocol);
}
