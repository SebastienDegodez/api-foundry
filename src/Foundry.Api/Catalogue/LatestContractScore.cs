using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The score of an API for the person who opens it: the contract its owner team just imported is scored first
/// (<see cref="ScoreContractCommand"/>), then the score is read (<see cref="ReadContractScoreQuery"/>). A contract that could not
/// be scored is logged and never hides the last score.
/// </summary>
internal sealed partial class LatestContractScore(ScoreContractUseCase score, ReadContractScoreUseCase read, ILogger<LatestContractScore> logger)
{
    public async Task<ContractScoreViewModel?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        var scoring = ScoringId.New();
        try
        {
            await score.HandleAsync(new ScoreContractCommand(scoring, api), cancellationToken);
        }
        catch (ContractNotScoredException unscored)
        {
            LogNotScored(logger, scoring.Value, unscored);
        }

        return await read.HandleAsync(new ReadContractScoreQuery(api), cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The contract imported last could not be scored ({ScoringId}): its last score is shown")]
    private static partial void LogNotScored(ILogger logger, Guid scoringId, Exception unscored);
}
