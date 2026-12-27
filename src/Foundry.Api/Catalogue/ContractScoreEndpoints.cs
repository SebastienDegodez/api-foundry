using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The score of the contract of an API on its page and on its card, signed in, no team space asked: the use case reads the teams of the user.
/// <c>GET /api/portal/apis/{name}/score</c>: the version scored, when, and its points for the agents and for the humans, those of
/// each criterion for the owner team alone; 204 without a body when there is none to read, an API the user does not see included.
/// Its owner team reads the score of the contract imported last, scored on the way (<see cref="LatestContractScore"/>).
/// <c>GET /api/portal/scores</c>: the status of every API whose score the user reads, for the cards of the catalogue.
/// <c>GET /api/portal/agents/contract-score?api=</c>: the same score, for the tool get_contract_score of API Foundry MCP, which calls it
/// on behalf of the person who connected the agent: always a document, whose <c>score</c> is <c>null</c> when there is none to read.
/// </summary>
internal static class ContractScoreEndpoints
{
    public static RouteGroupBuilder MapContractScore(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/score", async (string name, LatestContractScore latest, CancellationToken cancellationToken) =>
            await latest.OfAsync(new ApiName(name), cancellationToken) is { } score ? Results.Ok(score) : Results.NoContent());
        api.MapGet("/portal/scores", (ReadContractScoresUseCase read, CancellationToken cancellationToken) => read.HandleAsync(new ReadContractScoresQuery(), cancellationToken));
        api.MapGet("/portal/agents/contract-score", async ([FromQuery(Name = "api")] string? asked, LatestContractScore latest, CancellationToken cancellationToken) =>
            new AgentContractScoreView(string.IsNullOrWhiteSpace(asked) ? null : await latest.OfAsync(new ApiName(asked), cancellationToken)));
        return api;
    }
}

/// <summary>The score of an API for an agent; none for an API without points, or that the person does not see.</summary>
internal sealed record AgentContractScoreView(ContractScoreViewModel? Score);
