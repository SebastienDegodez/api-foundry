using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The repositories of the team spaces and the APIs assigned to them behind every port that asks for them, those of a space archived still
/// noted but without effect until it is restored (A2.2): it owns no API, reads no repository and receives no pull request. While nobody can
/// tell which spaces are archived, nobody can tell who owns a repository either. What <paramref name="journal"/> records stays whole.
/// </summary>
internal sealed class RepositoriesOfOpenSpaces(RepositoryJournal journal, IArchivedSpaces archives) : IRepositoryJournalGateway, ITeamBindings, IInstanceBindings
{
    public async Task<SpaceRepositories> ReadAsync(CancellationToken cancellationToken) =>
        (await journal.ReadAsync(cancellationToken).ConfigureAwait(false)).Archiving(await ArchivedAsync(cancellationToken).ConfigureAwait(false));

    public async Task RecordAsync(RepositoryDecisionId id, Func<SpaceRepositories, RepositoryDecision> decide, CancellationToken cancellationToken)
    {
        var archived = await ArchivedAsync(cancellationToken).ConfigureAwait(false);
        await journal.RecordAsync(id, held => decide(held.Archiving(archived)), cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new((await ReadAsync(cancellationToken).ConfigureAwait(false)).Owners().ScopesOf(teamSpaceId));

    public async ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken)
    {
        var held = await ReadAsync(cancellationToken).ConfigureAwait(false);
        return held.Owners().Assigning((await AssignmentsAsync(cancellationToken).ConfigureAwait(false)).InForce());
    }

    public async Task<ApiAssignments> AssignmentsAsync(CancellationToken cancellationToken) =>
        (await journal.AssignmentsAsync(cancellationToken).ConfigureAwait(false)).Archiving(await ArchivedAsync(cancellationToken).ConfigureAwait(false));

    private async Task<ArchivedSpaces> ArchivedAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await archives.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ArchivedSpacesUnreadableException unreadable)
        {
            throw new TeamRepositoriesUnreadableException(unreadable);
        }
    }
}
