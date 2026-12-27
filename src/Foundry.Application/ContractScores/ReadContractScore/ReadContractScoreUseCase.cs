using Foundry.Application.Shared;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadContractScoreQuery"/>: the last score kept of the contract of an API. The whole company reads its
/// totals, its owner team reads its points on each criterion too. None for an API never scored (an Events API has no OpenAPI
/// contract), for one no team owns, and for one the person does not see, which is never told apart from the others. A
/// partner is refused: the score never leaves the company.
/// </summary>
public sealed class ReadContractScoreUseCase(IKeptScoresGateway scores, IScoreReaders readers, IUserAuthorization authorization)
{
    public async Task<ContractScoreViewModel?> HandleAsync(ReadContractScoreQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var access = await readers.AccessAsync(query.Api, authorization.TeamSpaces(), cancellationToken);
        return access is not ScoreAccess.Nothing && await scores.OfAsync(query.Api, cancellationToken) is { } kept
            ? ContractScoreViewModel.Of(kept, access is ScoreAccess.Criteria)
            : null;
    }
}
