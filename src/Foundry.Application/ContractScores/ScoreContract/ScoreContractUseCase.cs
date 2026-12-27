using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ScoreContractCommand"/>, when a person of the owner team of an API comes to read its score: scores the
/// contract Microcks serves now (<see cref="ScoreHistory.After"/>), so that they correct it while they are at it. The next pass finds
/// the contract scored and adds nothing. Anyone else changes nothing: they read the last score as it is. Without an answer of
/// Microcks the last score stays, until the next pass; what nobody expected is refused with <see cref="ContractNotScoredException"/>, and leaves it too.
/// </summary>
public sealed class ScoreContractUseCase(IScoreReaders readers, IImportedContract imported, IContractReadingsGateway readings, IScoreStoreGateway scores, IUserAuthorization authorization)
{
    public async Task HandleAsync(ScoreContractCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        if (await readers.AccessAsync(command.Api, authorization.TeamSpaces(), cancellationToken) is not ScoreAccess.Criteria)
        {
            return;
        }

        try
        {
            await ScoreAsync(command.Api, cancellationToken);
        }
        catch (Exception unscored) when (unscored is not (OperationCanceledException or OutOfMemoryException))
        {
            throw new ContractNotScoredException(command.Api, unscored);
        }
    }

    /// <summary>Scores the contract imported last, dated by its reading: it is the one in force now.</summary>
    private async Task ScoreAsync(ApiName api, CancellationToken cancellationToken)
    {
        if (await imported.OfAsync(api, authorization.TeamSpaces(), cancellationToken) is not { } contract)
        {
            return;
        }

        var kept = await scores.OfAsync(api, cancellationToken);
        var next = ScoreHistory.After(kept, contract.Text, () => readings.Read(contract.Content, cancellationToken), contract.Text.ReadAt);
        if (next is not null && !ReferenceEquals(next, kept))
        {
            await scores.WriteAsync(next, cancellationToken);
        }
    }
}
