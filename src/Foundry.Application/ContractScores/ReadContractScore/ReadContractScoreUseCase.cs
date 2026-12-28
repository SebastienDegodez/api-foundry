using Foundry.Application.Shared;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadContractScoreQuery"/>: the last score kept of the contract of an API. The whole company reads its
/// totals and what each family of criteria adds up to, its owner team reads its points on each criterion too. None for an API never scored, for one that has no contract
/// Foundry scores now (a GraphQL API, a contract only proposed), for one no team owns, and for one the person does not see, which is never told apart from the others. A
/// partner is refused: the score never leaves the company.
/// </summary>
public sealed class ReadContractScoreUseCase(IKeptScoresGateway scores, IScoreReaders readers, IScorableContracts contracts, IUserAuthorization authorization)
{
    public async Task<ContractScoreViewModel?> HandleAsync(ReadContractScoreQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var access = await readers.AccessAsync(query.Api, authorization.TeamSpaces(), cancellationToken);
        return access is not ScoreAccess.Nothing
            && (await contracts.ApisAsync(cancellationToken)).Any(api => api.Name == query.Api)
            && await scores.OfAsync(query.Api, cancellationToken) is { } kept
            ? ContractScoreViewModel.Of(kept, access is ScoreAccess.Criteria)
            : null;
    }
}
