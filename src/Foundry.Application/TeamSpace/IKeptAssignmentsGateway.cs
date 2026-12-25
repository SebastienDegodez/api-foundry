using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the assignments of the APIs to the team spaces, as the administrators decided them (A4.1), read again on every call.</summary>
public interface IKeptAssignmentsGateway
{
    /// <summary>Every decision; fails with <see cref="ApiAssignmentsUnreadableException"/> when one cannot be read, since skipping it could open a right.</summary>
    Task<ApiAssignments> ReadAsync(CancellationToken cancellationToken);
}
