using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What an agent reads of the catalogue (EP-002-S02, FR-201, FR-202, NFR-02, NFR-03, NFR-05), no team space asked; without
/// signing in, the same two addresses read the « public » view alone (A5.2), and any API that is not public answers as an
/// API that does not exist (<c>ApiNotInCatalogue</c>, 404). Signed in:
/// <c>GET /llms.txt</c>, the index of the catalogue at the root of the portal, one entry per API of the internal view with
/// the address of its Markdown (<c>text/plain</c>), and <c>GET /api/portal/apis/{name}/context.md</c>, the context of an API
/// for an agent, its card in the catalogue and its page written in Markdown (<c>text/markdown</c>), with the address of the
/// Markdown of each of its operations and of each guide of its owner team; both in the language of the request. Neither reads Microcks: the entry point reads
/// the catalogue and the page as the last pass kept them, then hands them to the use case that writes them. The catalogue is
/// read first: it refuses a partner (<c>NotAnInternalUser</c>, 403) before the page could tell an API that exists from one
/// that does not. With <c>?operation=</c>, the context of an API answers the context of that operation instead, the document
/// of <c>/operations/{operation}/context.md</c> byte for byte (FR-202): the operation is a value, never a segment of the
/// address, so an agent names <c>GET /health</c> as the catalogue does; a blank one is an operation the API does not hold, never the
/// context of the whole API. It is read signed in only (401 otherwise): an agent whose
/// token expired signs in again, and never reads that an API it knows does not exist.
/// </summary>
internal static class AgentContextEndpoints
{
    /// <summary>The address of the index at the root of the portal (Q1: the <c>llms.txt</c> of llmstxt.org).</summary>
    public const string IndexPath = "/llms.txt";

    /// <summary>
    /// The catalogue the index points to (Q2): the internal view, the same for every internal team, whoever reads it; never
    /// « Mes API » first.
    /// </summary>
    private static readonly ReadCatalogueQuery Indexed = new(CatalogueScopeChoice.All, null);

    private const string Markdown = "text/markdown; charset=utf-8";
    private const string PlainText = "text/plain; charset=utf-8";

    public static RouteGroupBuilder MapApiContext(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/context.md", async (string name, string? operation, HttpRequest request, IServiceProvider services, CancellationToken cancellationToken) =>
        {
            if (operation is not null)
            {
                return IsSignedIn(request)
                    ? await OperationContextAsync(new ReadApiOperationQuery(new ApiName(name), operation), request, services, cancellationToken)
                    : Results.Challenge();
            }

            if (!IsSignedIn(request))
            {
                var published = await services.GetRequiredService<ReadPublicApiUseCase>().HandleAsync(new ReadPublicApiQuery(new ApiName(name)), cancellationToken);
                return Results.Text(services.GetRequiredService<WritePublicApiContextUseCase>().Handle(new WritePublicApiContextQuery(published, RequestLanguage.Of(request))), Markdown);
            }

            var card = await services.GetRequiredService<ReadCatalogueUseCase>().HandleAsync(Indexed, cancellationToken);
            var read = await services.GetRequiredService<ReadApiOperationUseCase>().HandleAsync(new ReadApiOperationQuery(new ApiName(name), null), cancellationToken);
            var guides = read.Owner.IsCommon() ? [] : (await services.GetRequiredService<ReadApiGuidesUseCase>().HandleAsync(new ReadApiGuidesQuery(new ApiName(name)), cancellationToken)).Guides;
            var channels = read.ServesEvents() && !read.Owner.IsCommon()
                ? await services.GetRequiredService<ListEventChannelsUseCase>().HandleAsync(new ListEventChannelsQuery(new ApiName(name)), cancellationToken)
                : [];
            var graphQl = read.ServesGraphQl() && !read.Owner.IsCommon()
                ? await services.GetRequiredService<ListGraphQlOperationsUseCase>().HandleAsync(new ListGraphQlOperationsQuery(new ApiName(name)), cancellationToken)
                : null;
            var grpc = read.ServesGrpc() && !read.Owner.IsCommon()
                ? await services.GetRequiredService<ListGrpcMethodsUseCase>().HandleAsync(new ListGrpcMethodsQuery(new ApiName(name)), cancellationToken)
                : null;
            return Results.Text(services.GetRequiredService<WriteApiContextUseCase>().Handle(new WriteApiContextQuery(card, read, RequestLanguage.Of(request)) { Guides = guides, Channels = channels, GraphQl = graphQl, Grpc = grpc }), Markdown);
        }).AllowAnonymous().KeptByNoCache();
        return api;
    }

    /// <summary>The context of an operation for an agent (FR-201), whichever address asks for it: its page, read once, with its channel for an Events API and what its schema or its contract says of it for a GraphQL or a gRPC one, written in Markdown.</summary>
    public static async Task<IResult> OperationContextAsync(ReadApiOperationQuery asked, HttpRequest request, IServiceProvider services, CancellationToken cancellationToken)
    {
        var page = await services.GetRequiredService<ReadApiOperationUseCase>().HandleAsync(asked, cancellationToken);
        var channel = page is { Operation: { } operation } && page.ServesEvents()
            ? await services.GetRequiredService<ReadEventChannelUseCase>().HandleAsync(new ReadEventChannelQuery(page.Api.Name, operation.Operation), cancellationToken)
            : null;
        var graphQl = page is { Operation: { } named } && page.ServesGraphQl()
            ? await services.GetRequiredService<ReadGraphQlOperationUseCase>().HandleAsync(new ReadGraphQlOperationQuery(page.Api.Name, named.Operation), cancellationToken)
            : null;
        var grpc = page is { Operation: { } method } && page.ServesGrpc()
            ? await services.GetRequiredService<ReadGrpcMethodUseCase>().HandleAsync(new ReadGrpcMethodQuery(page.Api.Name, method.Operation), cancellationToken)
            : null;
        return Results.Text(services.GetRequiredService<WriteOperationContextUseCase>().Handle(new WriteOperationContextQuery(page, RequestLanguage.Of(request)) { Channel = channel, GraphQl = graphQl, Grpc = grpc }), Markdown);
    }

    /// <summary>The index of the catalogue, at the root of the portal, beside <c>/api</c>: the internal view signed in, the public view otherwise.</summary>
    public static WebApplication MapCatalogueIndex(this WebApplication app)
    {
        app.MapGet(IndexPath, async (HttpRequest request, IServiceProvider services, CancellationToken cancellationToken) =>
        {
            var language = RequestLanguage.Of(request);
            if (!IsSignedIn(request))
            {
                var published = await services.GetRequiredService<ReadPublicCatalogueUseCase>().HandleAsync(new ReadPublicCatalogueQuery(), cancellationToken);
                return Results.Text(services.GetRequiredService<WritePublicCatalogueIndexUseCase>().Handle(new WritePublicCatalogueIndexQuery(published, language)), PlainText);
            }

            var catalogue = await services.GetRequiredService<ReadCatalogueUseCase>().HandleAsync(Indexed, cancellationToken);
            return Results.Text(services.GetRequiredService<WriteCatalogueIndexUseCase>().Handle(new WriteCatalogueIndexQuery(catalogue, language)), PlainText);
        }).AllowAnonymous().KeptByNoCache();
        return app;
    }

    /// <summary>
    /// Whether the request comes from a signed-in person or agent: anyone else reads the « public » view alone (A5.2), and an
    /// API that is not public answers as an API that does not exist.
    /// </summary>
    private static bool IsSignedIn(HttpRequest request) => request.HttpContext.User.Identity?.IsAuthenticated == true;
}
