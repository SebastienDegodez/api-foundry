using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The assignments of the APIs, those to a team space archived giving no owner until it is restored (A2.2). An API is neither assigned to such
/// a space nor withdrawn from it: that is asked while the journal records the decision, which the archiving of a space waits for, so that of the two made at
/// once the second is refused. What <paramref name="assignments"/> records stays whole.
/// </summary>
internal sealed class AssignmentsToOpenSpaces(IAssignmentJournalGateway assignments, IArchivedSpaces archives) : IAssignmentJournalGateway
{
    public async Task<ApiAssignments> ReadAsync(CancellationToken cancellationToken) =>
        (await assignments.ReadAsync(cancellationToken).ConfigureAwait(false)).Archiving(await archives.ReadAsync(cancellationToken).ConfigureAwait(false));

    public Task<ApiAssignmentDecision?> RecordAsync(
        ApiAssignmentDecisionId id, Func<ApiAssignments, CancellationToken, Task<ApiAssignmentDecision>> decide, CancellationToken cancellationToken) =>
        assignments.RecordAsync(
            id, async (held, token) => await decide(held.Archiving(await archives.ReadAsync(token).ConfigureAwait(false)), token).ConfigureAwait(false), cancellationToken);
}
