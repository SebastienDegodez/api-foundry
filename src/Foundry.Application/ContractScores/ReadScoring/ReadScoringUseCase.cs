using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadScoringQuery"/>: whether the score of an API is the one of its last contract. The whole company reads it,
/// as it reads the score; none for an API without a contract to score, not planned yet, that no team owns or that the person does
/// not see. A partner is refused: the score never leaves the company.
/// </summary>
public sealed class ReadScoringUseCase(IScoringTaskRepository tasks, IScoreReaders readers, IScorableContracts contracts, IUserAuthorization authorization)
{
    public async Task<ScoringViewModel?> HandleAsync(ReadScoringQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var access = await readers.AccessAsync(query.Api, authorization.TeamSpaces(), cancellationToken);
        return access is not ScoreAccess.Nothing
            && (await contracts.ApisAsync(cancellationToken)).Any(api => api.Name == query.Api)
            && await tasks.OfAsync(query.Api, cancellationToken) is { } task
            ? ScoringViewModel.Of(task, access is ScoreAccess.Criteria)
            : null;
    }
}
