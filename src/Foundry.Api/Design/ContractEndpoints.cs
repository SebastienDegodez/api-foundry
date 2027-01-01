using Foundry.Api.Security;
using Foundry.Api.Shared;
using Microsoft.AspNetCore.Mvc;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// The input contracts of a generation (E1.1, E1.11): an uploaded contract file, multipart field <c>contract</c>
/// (<c>POST /api/contracts</c>), an API Microcks has imported (<c>GET /api/microcks/apis/{name}/{version}</c>) and a
/// contract file on a branch of a repository the caller's team space reaches (<c>GET /api/repositories/contract</c>, forge
/// <c>github</c> unless named), each shown as its API, version and operations, and whether it describes calls (OpenAPI), messages (AsyncAPI), a GraphQL API or a gRPC service (E1.11); any other contract is refused. The
/// list of the APIs Microcks has imported, every one whatever its owner but those private to another team, which every route answers as absent (A5.3), the contract of one no team owns refused (A4.2) (<c>GET /api/microcks/apis</c>, API ownership rule; those of events too with <c>?events=true</c>, those of GraphQL with <c>?graphql=true</c>, the gRPC services with <c>?grpc=true</c>),
/// and the primary and secondary source of each contract of the caller's team space (<c>GET /api/contracts/sources</c>,
/// E2.4). Translates the request into the use cases' inputs; the rules live in Test design.
/// </summary>
internal static class ContractEndpoints
{
    /// <summary>The largest contract upload, a 10 MB request body: past it the request is 413.</summary>
    private const long LargestUpload = 10 * 1024 * 1024;

    public static RouteGroupBuilder MapContracts(this RouteGroupBuilder api)
    {
        // The form is read in the handler (no form binding, hence no antiforgery); another body is answered 415.
        api.MapPost("/contracts", async (HttpRequest request, InspectContractUseCase inspect, CancellationToken cancellation) =>
                ContractView.Of(await inspect.HandleAsync(new InspectContractQuery(await ContractUpload.DocumentAsync(request, cancellation)), cancellation)))
            .WithMetadata(new RequestSizeLimitAttribute(LargestUpload), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = LargestUpload });
        api.MapGet("/contracts/sources", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListContractSourcesUseCase sources) =>
            paging.Of(await sources.ListAsync(caller.Of(context), context.RequestAborted), answer => answer.Apis, (answer, rows) => answer with { Apis = [.. rows] }));
        api.MapGet("/microcks/apis", async (string? events, string? graphql, string? grpc, PagingIfAsked paging, HttpContext context, CallerTeamSpace caller, ListImportedApisUseCase list) =>
        {
            var teamSpace = caller.Of(context);
            var kinds = ImportedApiKinds.Rest | (MalformedRequestException.Flag(events, "events") ? ImportedApiKinds.Events : ImportedApiKinds.None) | (MalformedRequestException.Flag(graphql, "graphql") ? ImportedApiKinds.GraphQl : ImportedApiKinds.None)
                | (MalformedRequestException.Flag(grpc, "grpc") ? ImportedApiKinds.Grpc : ImportedApiKinds.None);
            return paging.Cut([.. (await list.ListAsync(kinds, context.RequestAborted)).Apis.Select(owned => ImportedApiView.Of(owned, teamSpace))]);
        });
        api.MapGet("/repositories/contract", async (string? forge, string? repository, string? branch, string? path, HttpContext context, CallerTeamSpace caller,
            [AsParameters] RepositoryContractUseCases use) =>
        {
            MalformedRequestException.RequireGiven(("repository", repository), ("branch", branch), ("path", path));
            return ContractView.Of(await use.Inspect.HandleAsync(new InspectContractQuery(await use.Retrieve.HandleAsync(new RetrieveRepositoryContractQuery(caller.Of(context),
                ContractLocation.Of(Forge.Named(forge ?? "github"), repository!, branch!, path!)), context.RequestAborted)), context.RequestAborted));
        });
        api.MapGet("/microcks/apis/{name}/{version}", async (string name, string version, RetrieveOwnedImportedContractUseCase retrieve, InspectContractUseCase inspect,
            CancellationToken cancellation) =>
            ContractView.Of(await inspect.HandleAsync(new InspectContractQuery(await retrieve.RetrieveAsync(ApiIdentity.Of(name, version), cancellation)), cancellation)));
        return api;
    }
}

/// <summary>The use cases the read of a repository's contract goes through, bound together to keep the endpoint's parameters few.</summary>
internal sealed record RepositoryContractUseCases(RetrieveRepositoryContractUseCase Retrieve, InspectContractUseCase Inspect);
