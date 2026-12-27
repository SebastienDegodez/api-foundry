using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The score of the contract of an API on its page and on its card, signed in, no team space asked: the use case reads the teams of the user.
/// <c>GET /api/portal/apis/{name}/score</c>: the version scored, when, and its points for the agents and for the humans, those of
/// each criterion for the owner team alone; 204 without a body when there is none to read, an API the user does not see included.
/// <c>GET /api/portal/scores</c>: the status of every API whose score the user reads, for the cards of the catalogue.
/// </summary>
internal static class ContractScoreEndpoints
{
    public static RouteGroupBuilder MapContractScore(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/score", async (string name, ReadContractScoreUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadContractScoreQuery(new ApiName(name)), cancellationToken) is { } score ? Results.Ok(score) : Results.NoContent());
        api.MapGet("/portal/scores", (ReadContractScoresUseCase read, CancellationToken cancellationToken) => read.HandleAsync(new ReadContractScoresQuery(), cancellationToken));
        return api;
    }
}
