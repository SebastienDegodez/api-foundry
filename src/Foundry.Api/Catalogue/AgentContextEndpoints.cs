using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What an agent reads of the catalogue (EP-002-S02, FR-201, FR-202, NFR-02, NFR-03, NFR-05), signed in, no team space asked:
/// <c>GET /llms.txt</c>, the index of the catalogue at the root of the portal, one entry per API of the internal view with
/// the address of its Markdown (<c>text/plain</c>), and <c>GET /api/portal/apis/{name}/context.md</c>, the context of an API
/// for an agent, its card in the catalogue and its page written in Markdown (<c>text/markdown</c>), with the address of the
/// Markdown of each of its operations; both in the language of the request. Neither reads Microcks: the entry point reads
/// the catalogue and the page as the last pass kept them, then hands them to the use case that writes them.
/// </summary>
internal static class AgentContextEndpoints
{
    /// <summary>The address of the index at the root of the portal (Q1: the <c>llms.txt</c> of llmstxt.org).</summary>
    public const string IndexPath = "/llms.txt";

    /// <summary>
    /// The catalogue the index points to (Q2): the internal view, the same for every internal team, whoever reads it; never
    /// « Mes API » first.
    /// </summary>
    private static readonly CatalogueFilter Indexed = new(CatalogueScope.All, null);

    public static RouteGroupBuilder MapApiContext(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/context.md", async (string name, HttpRequest request, ReadCatalogueUseCase catalogue, ReadApiOperationUseCase page, WriteApiContextUseCase write, CancellationToken cancellationToken) =>
        {
            var read = await page.HandleAsync(new ReadApiOperationQuery(new ApiName(name), null), cancellationToken);
            var card = await catalogue.HandleAsync(new ReadCatalogueQuery(Indexed), cancellationToken);
            return Results.Text(write.Handle(new WriteApiContextQuery(card, read, RequestLanguage.Of(request))), "text/markdown; charset=utf-8");
        });
        return api;
    }

    /// <summary>The index of the catalogue, at the root of the portal, beside <c>/api</c>, closed as every route but the probes.</summary>
    public static WebApplication MapCatalogueIndex(this WebApplication app)
    {
        app.MapGet(IndexPath, async (HttpRequest request, ReadCatalogueUseCase catalogue, WriteCatalogueIndexUseCase write, CancellationToken cancellationToken) =>
            Results.Text(
                write.Handle(new WriteCatalogueIndexQuery(await catalogue.HandleAsync(new ReadCatalogueQuery(Indexed), cancellationToken), RequestLanguage.Of(request))),
                "text/plain; charset=utf-8"));
        return app;
    }
}
