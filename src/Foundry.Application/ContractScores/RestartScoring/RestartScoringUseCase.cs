using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="RestartScoringCommand"/>: gives a failed scoring all its attempts again, the first one at the next minute. A
/// person who may change this API for its owner team alone: for anyone else, and for a scoring that did not fail, nothing changes.
/// </summary>
public sealed class RestartScoringUseCase(IScoringTaskRepository tasks, IScoreReaders readers, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RestartScoringCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        if (await readers.AccessAsync(command.Api, authorization.ChangeableTeamSpaces(command.Api), cancellationToken) is not ScoreAccess.Criteria
            || await tasks.OfAsync(command.Api, cancellationToken) is not { } known)
        {
            return;
        }

        var task = known.Restarted(clock.GetUtcNow());
        if (!ReferenceEquals(task, known))
        {
            await tasks.WriteAsync(task, cancellationToken);
        }
    }
}
