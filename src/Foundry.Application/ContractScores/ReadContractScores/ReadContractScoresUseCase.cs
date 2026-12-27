using Foundry.Application.Shared;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ReadContractScoresQuery"/>: the status of the contract of each API the person may read the score of, and what Foundry and Microcks add to it, by the
/// same rules as the score of one API: none for an API never scored, for one that has no OpenAPI contract now, for one no team
/// owns and for one they do not see. A partner is refused: the score never leaves the company.
/// </summary>
public sealed class ReadContractScoresUseCase(IKeptScoresGateway scores, IKeptContributionsGateway contributions, IScoreReaders readers, IScorableContracts contracts, IUserAuthorization authorization)
{
    public async Task<ContractScoresViewModel> HandleAsync(ReadContractScoresQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var readable = (await readers.ReadableAsync(authorization.TeamSpaces(), cancellationToken)).ToHashSet();
        readable.IntersectWith((await contracts.ApisAsync(cancellationToken)).Select(api => api.Name));
        readable.IntersectWith(query.Among ?? readable);
        var added = await contributions.LastOfAsync(readable, cancellationToken);
        return new([.. (await scores.LastOfAsync(readable, cancellationToken))
            .Select(kept => ApiScoreViewModel.Of(kept, added.GetValueOrDefault(kept.Origin.Text.Api.Name)))
            .OrderBy(score => score.Api, StringComparer.Ordinal)]);
    }
}
