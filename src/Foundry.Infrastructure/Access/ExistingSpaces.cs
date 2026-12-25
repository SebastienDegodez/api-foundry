using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IExistingSpaces"/> (A2.2): the spaces where a role or a right on an API was decided, those the settings bind
/// or a folder names (published by Team context) and those the state of the instance keeps anything under
/// (<see cref="IStateSpaces"/>). It decides nothing.
/// </summary>
/// <param name="unread">Told why a source left out of <see cref="ReadableAsync"/> cannot be read.</param>
internal sealed class ExistingSpaces(
    IKeptRolesGateway roles, IKeptApiRightsGateway rights, IDeclaredTeamSpaces declared, IStateSpaces state, string administratorsGroup, Action<string> unread) : IExistingSpaces
{
    public async Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken)
    {
        var spaces = new List<TeamSpaceId>();
        foreach (var source in Sources())
        {
            spaces.AddRange(await source(cancellationToken));
        }

        return spaces;
    }

    public async Task<IReadOnlyCollection<TeamSpaceId>> ReadableAsync(CancellationToken cancellationToken)
    {
        var spaces = new List<TeamSpaceId>();
        foreach (var source in Sources())
        {
            spaces.AddRange(await ReadableAsync(source, cancellationToken));
        }

        return spaces;
    }

    public IReadOnlyCollection<TeamSpaceId> Reserved() => TeamSpaceId.IsTeamSpace(administratorsGroup) ? [new TeamSpaceId(administratorsGroup)] : [];

    private IEnumerable<Func<CancellationToken, Task<IEnumerable<TeamSpaceId>>>> Sources() =>
    [
        async token => (await roles.ReadAllAsync(token)).DecidedSpaces,
        async token => (await rights.ReadAllAsync(token)).Select(given => given.Space),
        async token => await declared.DeclaredAsync(token),
        async token => await state.ReadAsync(token),
    ];

    private async Task<IEnumerable<TeamSpaceId>> ReadableAsync(Func<CancellationToken, Task<IEnumerable<TeamSpaceId>>> source, CancellationToken cancellationToken)
    {
        try
        {
            return await source(cancellationToken);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or DbException or TeamRepositoriesUnreadableException
            or ApiAssignmentsUnreadableException)
        {
            unread((error.InnerException ?? error).Message);
            return [];
        }
    }
}
