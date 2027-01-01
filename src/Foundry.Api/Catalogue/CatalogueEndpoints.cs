using Microsoft.AspNetCore.Mvc;
using System.Text;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractScores;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue of the portal (FR-101, FR-102, NFR-03): <c>GET /api/portal/catalogue?scope=all|mine|common&amp;protocol=&amp;state=</c>,
/// signed in, no team space asked. <c>scope</c> is « Toutes » (<c>all</c>, the default), « Mes API » (<c>mine</c>: every
/// team of the caller's identity, never the administrators' group) or « Sans propriétaire » (<c>common</c>); any other value is a
/// bare 400. <c>protocol</c> keeps the APIs served with it; none, every protocol. It reads what the last pass of the
/// projection kept, never Microcks. <c>GET /api/portal/apis/{name}/changes</c>, signed in, no team space asked: the
/// « Changements » page of an API, its versions proposed before their merge compared with the version in force (FR-301),
/// each breaking change with its migration guide published or not (FR-304); <c>GET /api/portal/apis/{name}/changes.md</c>:
/// that page written in Markdown for an agent (<c>text/markdown</c>), in the language of the request (FR-201, NFR-05); with
/// <c>?since=</c>, what came into force since that version, which the tool get_changes of API Foundry MCP reads: the version is
/// a value, never a segment of the address, and a blank one is a version the API never had, never the whole page.
/// <c>state</c> keeps the APIs without contract (<c>without-contract</c>) or those whose proposed contract is in review or
/// accepted (<c>proposed</c>), or those with at least one contract / traffic divergence not accepted (<c>divergences</c>,
/// « avec écarts », EP-001-S10); none, every state; any other value is a bare 400 (EP-001-S15). <c>sort</c> orders the APIs
/// by name (<c>name</c>, the default) or by last verification (<c>verified</c>: the most recently checked first, those never
/// checked last); any other value is a bare 400. The answer counts the APIs listed, their teams and the APIs of each scope
/// under the other filters (<c>counts</c>, EP-001-S19). <c>GET /api/portal/apis/{name}/proposed-contract</c>:
/// the proposed contract of an API without contract, its shape only (FR-107). <c>GET /api/portal/search?q=</c>, signed in, no
/// team space asked: the APIs, operations and fields of the catalogue whose name each word typed starts (FR-106).
/// <c>GET /api/portal/apis/{name}/channels?operation=</c>: the channel of an operation of an Events API, its messages, their
/// fields and the servers it is on (FR-101, FR-103); the operation is a value, never a segment of the address: nearly every channel holds a slash.
/// <c>GET /api/portal/apis/{name}/operations/{operation}/context.md</c>: the context of an operation for an agent, its page
/// written in Markdown (<c>text/markdown</c>) in the language of the request (FR-201, NFR-05).
/// <c>POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try</c>, signed in, no team space asked:
/// the trial of a reviewed example on the mock of the API, with the values the person changed when there is a body (P1.5), <c>{ status, mediaType, body }</c> as the mock answered, or
/// a bare 502 when the mock does not answer (FR-104, FR-105).
/// </summary>
internal static class CatalogueEndpoints
{
    public static RouteGroupBuilder MapCatalogue(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/catalogue", async (string? scope, string? protocol, string? state, string? sort, ReadCatalogueUseCase read, CancellationToken cancellationToken) =>
            CatalogueView.Of(await read.HandleAsync(new ReadCatalogueQuery(ScopeOf(scope), ProtocolOf(protocol), StateOf(state)) { Order = OrderOf(sort) }, cancellationToken)));
        // EP-003-S02: the « Changements » page of an API, as the last pass kept it (FR-301, NFR-03).
        api.MapGet("/portal/apis/{name}/changes", async (string name, Paging paging, ReadApiChangesUseCase read, CancellationToken cancellationToken) =>
            ApiChangesView.Of(await read.HandleAsync(new ReadApiChangesQuery(new ApiName(name)), cancellationToken), paging)).OfAnApiSeen();
        // EP-003-S09: the « Changements » page of an API for an agent, the same document as the page, read once, written in
        // Markdown in the language of the request (FR-201, FR-304, NFR-05); since a version, for the tool get_changes.
        api.MapGet("/portal/apis/{name}/changes.md", async (string name, string? since, HttpRequest request, ReadApiChangesUseCase read, WriteChangesContextUseCase write, CancellationToken cancellationToken) =>
            Results.Text(
                write.Handle(new WriteChangesContextQuery(new ApiName(name), await read.HandleAsync(new ReadApiChangesQuery(new ApiName(name)) { Since = since }, cancellationToken), RequestLanguage.Of(request))),
                "text/markdown; charset=utf-8")).KeptByNoCache();
        // EP-001-S04: the page of an API and of one of its operations, as the last pass kept them (FR-103, FR-105, NFR-03).
        api.MapGet("/portal/apis/{name}/operations", async (string name, ReadApiOperationUseCase read, CancellationToken cancellationToken) =>
            ApiOperationView.Of(await read.HandleAsync(new ReadApiOperationQuery(new ApiName(name), null), cancellationToken)));
        // An operation without operationId is named by its verb and path (« GET /health »), read back by OperationSegment.
        api.MapGet("/portal/apis/{name}/operations/{operation}", async (string name, string operation, ReadApiOperationUseCase read, CancellationToken cancellationToken) =>
            ApiOperationView.Of(await read.HandleAsync(new ReadApiOperationQuery(new ApiName(name), OperationSegment.Of(operation)), cancellationToken)));
        // FR-101, FR-103: the channel of an operation of an Events API, its messages and its servers, as the last pass kept them.
        api.MapGet("/portal/apis/{name}/channels", async (string name, string? operation, ReadEventChannelUseCase read, CancellationToken cancellationToken) =>
            EventChannelView.Of(await read.HandleAsync(new ReadEventChannelQuery(new ApiName(name), operation ?? string.Empty), cancellationToken)));
        // EP-002-S01: the context of an operation for an agent, the page of the operation as the last pass kept it, written
        // in Markdown in the language of the request (FR-201, NFR-05): the same document as the page, read once.
        api.MapGet("/portal/apis/{name}/operations/{operation}/context.md", (string name, string operation, HttpRequest request, IServiceProvider services, CancellationToken cancellationToken) =>
            AgentContextEndpoints.OperationContextAsync(new ReadApiOperationQuery(new ApiName(name), OperationSegment.Of(operation)), request, services, cancellationToken)).KeptByNoCache();
        // EP-001-S08: the trial of a reviewed example of an operation on the mock of its API, relayed by the server to the
        // mock and nowhere else (FR-104, FR-105): the answer of the mock as it is, whatever its status, in its envelope; a
        // mock that does not answer is a bare 502, no answer invented. A query: it changes nothing in Foundry.
        // The body, when there is one, holds the values the person changed (P1.5), which Foundry neither keeps nor logs.
        api.MapPost("/portal/apis/{name}/operations/{operation}/examples/{example}/try", async Task<IResult> (string name, string operation, string example, TrialChangesRequest? changes, TryExampleOnMockUseCase trying, CancellationToken cancellationToken) =>
        {
            try
            {
                return TypedResults.Ok(await trying.HandleAsync(new TryExampleOnMockQuery(new ApiName(name), OperationSegment.Of(operation), example) { Changes = changes?.ToChanges() }, cancellationToken));
            }
            catch (MockUnreachableException)
            {
                return TypedResults.StatusCode(StatusCodes.Status502BadGateway);
            }
        }).WithMetadata(new RequestSizeLimitAttribute(TrialChangesRequest.Largest), new LongText("body", TrialChangesRequest.Largest),
            new LongText("path", TrialAddressChanges.LongestWritten), new LongText("query", TrialAddressChanges.LongestWritten));
        // FR-101, FR-103: the queries and the mutations of a GraphQL API with their description, then one of them, as the last pass kept its schema.
        api.MapGet("/portal/apis/{name}/graphql", async (string name, ListGraphQlOperationsUseCase list, CancellationToken cancellationToken) =>
            GraphQlOperationsView.Of(await list.HandleAsync(new ListGraphQlOperationsQuery(new ApiName(name)), cancellationToken)));
        api.MapGet("/portal/apis/{name}/graphql/operation", async (string name, string? operation, ReadGraphQlOperationUseCase read, CancellationToken cancellationToken) =>
            GraphQlOperationView.Of(await read.HandleAsync(new ReadGraphQlOperationQuery(new ApiName(name), operation ?? string.Empty), cancellationToken)));
        // The methods of a gRPC service with their description and the direction of their streams, and the page of one of them: its messages, its call.
        api.MapGet("/portal/apis/{name}/grpc", async (string name, ListGrpcMethodsUseCase list, CancellationToken cancellationToken) =>
            GrpcMethodsView.Of(await list.HandleAsync(new ListGrpcMethodsQuery(new ApiName(name)), cancellationToken)));
        api.MapGet("/portal/apis/{name}/grpc/method", async (string name, string? method, ReadGrpcMethodUseCase read, CancellationToken cancellationToken) =>
            GrpcMethodView.Of(await read.HandleAsync(new ReadGrpcMethodQuery(new ApiName(name), method ?? string.Empty), cancellationToken)));
        // EP-001-S05: the APIs, operations and fields whose name a word typed starts, as the last pass kept them (FR-106, NFR-02).
        api.MapGet("/portal/search", async (string? q, SearchCatalogueUseCase search, ReadContractScoresUseCase scores, CancellationToken cancellationToken) =>
        {
            var found = await search.HandleAsync(new SearchCatalogueQuery(Term(q)), cancellationToken);
            return CatalogueSearchView.Of(found, await scores.HandleAsync(new ReadContractScoresQuery([.. found.Results.Select(result => result.Api.Name).Distinct()]), cancellationToken));
        });
        // EP-001-S15: the proposed contract of an API without contract, as the last pass kept it (FR-107, NFR-02).
        api.MapGet("/portal/apis/{name}/proposed-contract", async (string name, Paging paging, ReadProposedContractUseCase read, CancellationToken cancellationToken) =>
            paging.Of(ProposedContractPageView.Of(await read.HandleAsync(new ReadProposedContractQuery(new ApiName(name)), cancellationToken)), answer => answer.Operations, (answer, rows) => answer with { Operations = rows })).OfAnApiSeen();
        // EP-004-S02: the contract in force of an API as the catalogue serves it to a typed client's generator, its only server
        // the mock of the API (FR-401, Q2): what foundry client generate hands to Kiota, no more than the page shows. EP-004-S04:
        // ?version= asks for the version a lock of Kiota fixes (FR-405, Q1).
        api.MapGet("/portal/apis/{name}/client-contract", async (string name, string? version, ReadClientContractUseCase read, CancellationToken cancellationToken) =>
            ClientContractView.Of(await read.HandleAsync(
                new ReadClientContractQuery(new ApiName(name)) { Version = string.IsNullOrWhiteSpace(version) ? null : new ApiVersion(version) }, cancellationToken)));
        // P1.3: the contract in force of an API as Microcks imported it, unchanged, as a file.
        api.MapGet("/portal/apis/{name}/contract", async (string name, HttpContext context, DownloadContractUseCase download, CancellationToken cancellationToken) =>
        {
            var file = await download.HandleAsync(new DownloadContractQuery(new ApiName(name)), cancellationToken);
            context.Response.Headers.ContentDisposition = "attachment; filename=\"" + file.Name + "\"";
            return Results.Text(file.Text, file switch { { GraphQl: true } => "application/graphql", { Proto: true } => "text/plain", { Json: true } => "application/json", _ => "application/yaml" }, Encoding.UTF8);
        });
        // EP-004-S02: the generator Foundry pins and the packages of its client, the same for every API (FR-411, AC-05).
        api.MapGet("/portal/client-generator", (ReadClientGeneratorUseCase read) => read.Handle(new ReadClientGeneratorQuery()));
        // EP-003-S06: the notices to the consumers kept for the team space of the caller (FR-303, Q3).
        api.MapGet("/consumer-notices", async (Paging paging, HttpContext context, CallerTeamSpace caller, ReadConsumerNoticesUseCase read, CancellationToken cancellationToken) =>
            ConsumerNoticesView.Of(await read.HandleAsync(new ReadConsumerNoticesQuery(caller.Of(context)), cancellationToken), paging));
        return api;
    }

    /// <summary>The scope the request names, <c>all</c> when it names none; the use case reads the user's teams for <c>mine</c>.</summary>
    private static CatalogueScopeChoice ScopeOf(string? scope) => scope switch
    {
        null or "" or "all" => CatalogueScopeChoice.All,
        "mine" => CatalogueScopeChoice.Mine,
        "common" => CatalogueScopeChoice.Common,
        _ => throw new MalformedRequestException("scope"),
    };

    /// <summary>The state of the contract the request names: every state when it names none (EP-001-S15, EP-001-S10).</summary>
    private static ContractState? StateOf(string? state) => state switch
    {
        null or "" => null,
        "without-contract" => ContractState.WithoutContract,
        "proposed" => ContractState.Proposed,
        "divergences" => ContractState.WithDivergences,
        _ => throw new MalformedRequestException("state"),
    };

    /// <summary>The order the request names: by name when it names none (EP-001-S19).</summary>
    private static CatalogueOrderChoice OrderOf(string? sort) => sort switch
    {
        null or "" or "name" => CatalogueOrderChoice.Name,
        "verified" => CatalogueOrderChoice.LastVerification,
        _ => throw new MalformedRequestException("sort"),
    };

    /// <summary>The term searched: none is the empty one, which finds nothing.</summary>
    // Stryker disable once String : a missing term searches the empty one, which finds nothing, as any term no name starts with does
    private static string Term(string? q) => q ?? string.Empty;

    private static ApiProtocol? ProtocolOf(string? protocol) => string.IsNullOrWhiteSpace(protocol) ? null : new ApiProtocol(protocol);
}
