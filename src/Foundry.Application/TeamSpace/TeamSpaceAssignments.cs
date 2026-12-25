using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceAssignments"/>: the assignments in force of the journal (A4.1). No entry point: the
/// downstream adapters of Test design, Proposal and the Catalogue call it through the interface.
/// </summary>
public sealed class TeamSpaceAssignments(IKeptAssignmentsGateway journal) : ITeamSpaceAssignments
{
    public async ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => (await journal.ReadAsync(cancellationToken)).InForce();
}
