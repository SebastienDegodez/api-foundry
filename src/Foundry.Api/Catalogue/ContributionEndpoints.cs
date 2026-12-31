using Foundry.Api.Shared;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What Foundry and Microcks add to an API, on its page, beside the score of its contract and for the same readers.
/// <c>GET /api/portal/apis/{name}/contribution</c>: the total, the points of each need for the owner team alone, and how it moved; 204 without a
/// body when there is none to read, a part not read yet included, 404 for an API the user does not see.
/// </summary>
internal static class ContributionEndpoints
{
    public static RouteGroupBuilder MapContribution(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/contribution", async (string name, ReadContributionUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadContributionQuery(new ApiName(name)), cancellationToken) is { } contribution ? Results.Ok(contribution) : Results.NoContent()).OfAnApiSeen();
        return api;
    }
}
