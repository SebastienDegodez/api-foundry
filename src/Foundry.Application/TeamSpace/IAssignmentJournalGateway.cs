using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the journal of the administrators' decisions on the assignment of the APIs (A4.1, principle 7), to which one is appended,
/// never rewritten; read through <see cref="IKeptAssignmentsGateway"/>.
/// </summary>
public interface IAssignmentJournalGateway : IKeptAssignmentsGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from what is held at that very moment: nobody else
    /// records meanwhile, so that what it reads itself, the partners of the API, is as recent as can be. A refusal of it records
    /// nothing. Answers the decision recorded; none when this identifier was recorded before.
    /// </summary>
    Task<ApiAssignmentDecision?> RecordAsync(
        ApiAssignmentDecisionId id, Func<ApiAssignments, CancellationToken, Task<ApiAssignmentDecision>> decide, CancellationToken cancellationToken);
}
