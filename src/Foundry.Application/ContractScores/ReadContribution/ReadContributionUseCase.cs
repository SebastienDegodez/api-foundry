using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadContributionQuery"/>: what Foundry and Microcks add to an API, apart from the score of its contract,
/// which it never reads nor changes, and for the same readers: the whole company reads the total, its owner team the points of
/// each need too. The total is counted now, its moves are those the passes kept. None for an API the person does not see or that no team owns, for one without an OpenAPI contract, and while
/// the passes could not read all it counts: what is not known is never told as zero. A partner is refused.
/// </summary>
public sealed class ReadContributionUseCase(IApisInUse apis, IKeptContributionsGateway contributions, IScoreReaders readers, IUserAuthorization authorization)
{
    public async Task<ContributionViewModel?> HandleAsync(ReadContributionQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var access = await readers.AccessAsync(query.Api, authorization.TeamSpaces(), cancellationToken);
        if (access is ScoreAccess.Nothing || await apis.OfAsync(query.Api, cancellationToken) is not { } used)
        {
            return null;
        }

        var kept = await contributions.OfAsync(query.Api, cancellationToken);
        return ContributionViewModel.Of(ContributionGrid.Count(used), kept?.Moves ?? [], access is ScoreAccess.Criteria) with { TrafficComparedAt = used.ComparedAt() };
    }
}
