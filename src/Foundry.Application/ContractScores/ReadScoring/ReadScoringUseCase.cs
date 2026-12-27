using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadScoringQuery"/>: whether the score of an API is the one of its last contract. The whole company reads it,
/// as it reads the score; none for an API without a contract to score, that no team owns or that the person does not see. A
/// contract no scoring knows yet, another text of the same version included, is to do. A partner is refused: the score never leaves the company.
/// </summary>
public sealed class ReadScoringUseCase(IScoringTaskRepository tasks, IScoreReaders readers, IScorableContracts contracts, IUserAuthorization authorization)
{
    public async Task<ScoringViewModel?> HandleAsync(ReadScoringQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var access = await readers.AccessAsync(query.Api, authorization.TeamSpaces(), cancellationToken);
        if (access is ScoreAccess.Nothing || (await contracts.ApisAsync(cancellationToken)).FirstOrDefault(api => api.Name == query.Api) is not { } shown)
        {
            return null;
        }

        var (contract, task) = (await contracts.ContractOfAsync(shown, cancellationToken), await tasks.OfAsync(query.Api, cancellationToken));
        return contract is null && task is null
            ? null
            : ScoringViewModel.Of(contract?.Text ?? ScoredText.Awaited(shown), task, await MayChangeAsync(query.Api, cancellationToken));
    }

    private async Task<bool> MayChangeAsync(ApiName api, CancellationToken cancellationToken) =>
        await readers.AccessAsync(api, authorization.ChangeableTeamSpaces(api), cancellationToken) is ScoreAccess.Criteria;
}
