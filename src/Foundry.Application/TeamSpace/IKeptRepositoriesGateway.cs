using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the repositories of the team spaces, those the settings of the instance bind and those the decisions of its administrators
/// attach (A2.8), read again on every call.
/// </summary>
public interface IKeptRepositoriesGateway
{
    /// <summary>Every repository held; fails with <see cref="TeamRepositoriesUnreadableException"/> when a decision cannot be read, since skipping it could open a right.</summary>
    Task<SpaceRepositories> ReadAsync(CancellationToken cancellationToken);
}
