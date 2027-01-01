using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The score of the contract of an API on its page and on its card, signed in, no team space asked: the use case reads the teams of the user.
/// <c>GET /api/portal/apis/{name}/score</c>: the version scored, when, and its points for the agents and for the humans, those of
/// each criterion for the owner team alone; 204 without a body when there is none to read, 404 for an API the user does not see.
/// Reading counts nothing: a contract is scored after its import (<see cref="RunScoringsUseCase"/>).
/// <c>GET /api/portal/apis/{name}/scoring</c>: whether this score is the one of the last contract; 204 when there is nothing to tell.
/// <c>POST /api/portal/apis/{name}/scoring/restart</c>: the owner team has a scoring that failed tried again; 204 whatever it changed.
/// <c>GET /api/portal/scores</c>: the status of every API whose score the user reads, for the page « Qualité » of the catalogue.
/// <c>GET /api/agent-findings</c>: what the contracts of the caller's team space lack for an agent, that their audit does not tell, for « Quality ».
/// <c>GET /api/portal/agents/contract-score?api=</c>: the same score, for the tool get_contract_score of API Foundry MCP, which calls it
/// on behalf of the person who connected the agent: always a document, whose <c>score</c> is <c>null</c> when there is none to read,
/// with its codes put in words and, apart, what Foundry and Microcks add (<see cref="AgentContractScoreView"/>).
/// <c>POST /api/portal/agents/contract-score</c>: the points of the contract in the body, not imported, for the tool score_contract
/// (<see cref="AgentContractAppraisalView"/>); a POST for the size of the text alone, nothing of it is kept.
/// </summary>
internal static class ContractScoreEndpoints
{
    /// <summary>The largest contract scored before its import, a 10 MB request body as an uploaded contract: past it the request is 413.</summary>
    private const long LargestContract = 10 * 1024 * 1024;

    /// <summary>The most characters of a contract an agent submits: what a body of that size carries, as JSON writes it.</summary>
    private const int LongestContract = 10_000_000;

    public static RouteGroupBuilder MapContractScore(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/score", async (string name, ReadContractScoreUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadContractScoreQuery(new ApiName(name)), cancellationToken) is { } score ? Results.Ok(score) : Results.NoContent()).OfAnApiSeen();
        api.MapGet("/portal/apis/{name}/scoring", async (string name, ReadScoringUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadScoringQuery(new ApiName(name)), cancellationToken) is { } scoring ? Results.Ok(scoring) : Results.NoContent()).OfAnApiSeen();
        api.MapPost("/portal/apis/{name}/scoring/restart", async (string name, RestartScoringUseCase restart, IHostApplicationLifetime lifetime) =>
        {
            await restart.HandleAsync(new RestartScoringCommand(ScoringId.New(), new ApiName(name)), lifetime.ApplicationStopping);
            return Results.NoContent();
        }).OfAnApiSeen();
        api.MapGet("/portal/scores", async (Paging paging, ReadContractScoresUseCase read, CancellationToken cancellationToken) =>
            paging.Of(await read.HandleAsync(new ReadContractScoresQuery(), cancellationToken), answer => answer.Scores, (answer, rows) => answer with { Scores = rows }));
        api.MapGet("/agent-findings", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListAgentFindingsUseCase list) =>
            paging.Of(await list.HandleAsync(new ListAgentFindingsQuery(caller.Of(context)), context.RequestAborted), answer => answer.Findings, (answer, rows) => answer with { Findings = rows }));
        api.MapGet("/portal/agents/contract-score", async ([FromQuery(Name = "api")] string? asked, HttpRequest request, ReadContractScoreUseCase read, ReadScoringUseCase scoring, AgentContribution added, CancellationToken cancellationToken) =>
            string.IsNullOrWhiteSpace(asked)
                ? AgentContractScoreView.Nothing
                : AgentContractScoreView.Of(
                    await read.HandleAsync(new ReadContractScoreQuery(new ApiName(asked)), cancellationToken),
                    await scoring.HandleAsync(new ReadScoringQuery(new ApiName(asked)), cancellationToken),
                    await added.OfAsync(new ApiName(asked), cancellationToken),
                    RequestLanguage.Of(request)));
        api.MapPost("/portal/agents/contract-score", async (AgentContractBody? given, HttpRequest request, AppraiseContractUseCase appraise, ContractAppraisals appraisals, CancellationToken cancellationToken) =>
                AgentContractAppraisalView.Of(await appraisals.OfAsync(appraise, new AppraiseContractQuery(given?.Contract ?? string.Empty), cancellationToken), RequestLanguage.Of(request)))
            .WithMetadata(new RequestSizeLimitAttribute(LargestContract), new LongText("contract", LongestContract));
        return api;
    }
}
