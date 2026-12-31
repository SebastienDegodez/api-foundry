using Foundry.Api.Shared;
using System.Security.Claims;
using System.Text;
using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>
/// The pipelines trusted to read the contract of an API (EP-007, principle 7). <c>GET /api/portal/apis/{name}/trusted-pipelines</c>: those of one API, for
/// its page. <c>POST</c> of the same path, body <c>{ "repository": "payments-team/acme-payments-docs" }</c>, authorises the one of a repository of
/// GitHub; <c>DELETE …/{owner}/{repository}</c> revokes it, <c>DELETE …/{organization}/{project}/{repository}</c> that of an SDK repository of Azure DevOps; both answer the list of the API as it now is. <c>GET /api/admin/trusted-pipelines</c>:
/// those of every API, for an administrator of the instance.
/// </summary>
internal static class TrustedPipelineEndpoints
{
    public static RouteGroupBuilder MapTrustedPipelines(this RouteGroupBuilder api)
    {
        const string Pipelines = "/portal/apis/{name}/trusted-pipelines";
        api.MapAdministration().MapGet("/trusted-pipelines", async (ListTrustedPipelinesUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        api.MapGet(Pipelines, async (string name, ReadApiPipelinesUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadApiPipelinesQuery(new ApiName(name)), cancellationToken)).OfAnApiSeen();
        api.MapPost(Pipelines, async (string name, TrustedPipelineBody? body, HttpContext context, AuthorisePipelineUseCase authorise, ReadApiPipelinesUseCase read, IHostApplicationLifetime lifetime) =>
        {
            var access = AccessOf(name, body?.Repository?.Trim());
            await authorise.HandleAsync(new AuthorisePipelineCommand(NewId(), access), lifetime.ApplicationStopping);
            return await read.HandleAsync(new ReadApiPipelinesQuery(access.Api), context.RequestAborted);
        }).OfAnApiSeen();
        api.MapDelete(Pipelines + "/{owner}/{repository}", (string name, string owner, string repository, HttpContext context, [AsParameters] RevocationUseCases use, IHostApplicationLifetime lifetime) =>
            RevokedAsync(AccessOf(name, owner + "/" + repository), use, lifetime, context.RequestAborted));
        api.MapDelete(Pipelines + "/{organization}/{project}/{repository}", (string name, string organization, string project, string repository, HttpContext context,
            [AsParameters] RevocationUseCases use, IHostApplicationLifetime lifetime) =>
            RevokedAsync(new PipelineAccess(new ApiName(name), new RepositoryName(Forge.AzureDevOps, organization + "/" + project + "/" + repository)), use, lifetime, context.RequestAborted));
        return api;
    }

    private static async Task<TrustedPipelinesViewModel> RevokedAsync(PipelineAccess access, RevocationUseCases use, IHostApplicationLifetime lifetime, CancellationToken cancellationToken)
    {
        await use.Revoke.HandleAsync(new RevokePipelineCommand(NewId(), access), lifetime.ApplicationStopping);
        return await use.Read.HandleAsync(new ReadApiPipelinesQuery(access.Api), cancellationToken);
    }

    /// <summary>
    /// The contract in force of an API, its YAML text, for a trusted pipeline alone, by the token its forge signs
    /// (<c>GET /api/portal/apis/{name}/pipeline-contract</c>). Anyone else, a person included, is refused as a pipeline nobody trusts.
    /// </summary>
    public static RouteGroupBuilder MapPipelineContracts(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/pipeline-contract", async (string name, ClaimsPrincipal caller, ReadPipelineContractUseCase read, CancellationToken cancellationToken) =>
        {
            var asked = new ApiName(name);
            var run = SdkPipelines.WorkflowOf(caller) ?? throw new PipelineNotTrustedException(asked);
            var contract = await read.HandleAsync(new ReadPipelineContractQuery(asked, run), cancellationToken);
            return Results.Bytes(Encoding.UTF8.GetBytes(contract.Content), "application/yaml");
        });
        return api;
    }

    /// <summary>A pipeline is authorised by its name on GitHub alone, so that a repository named here is one of it; one of Azure DevOps is trusted by its gift as an SDK repository.</summary>
    private static PipelineAccess AccessOf(string api, string? repository) => new(new ApiName(api), new RepositoryName(Forge.GitHub, repository ?? string.Empty));

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The body of a pipeline authorised: its repository on GitHub, <c>owner/name</c>.</summary>
internal sealed record TrustedPipelineBody(string? Repository);

/// <summary>What a revocation asks for: the pipeline revoked, then the list of the API as it now is.</summary>
internal sealed record RevocationUseCases(RevokePipelineUseCase Revoke, ReadApiPipelinesUseCase Read);
