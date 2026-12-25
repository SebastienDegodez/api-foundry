using System.Data.Common;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The repositories of the team spaces, the settings of the instance (<see cref="ConfiguredTeamBindings"/>) and the journal of the
/// administrators' decisions together (A2.8), behind every port that asks for them. The journal is read again on every call, so that
/// a detachment holds from the next request on, whichever replica serves it. One that cannot be read answers nobody, not even with
/// what the settings bind, since a decision could change it; the operator is told once, until it is read again. The assignments of the
/// APIs, kept in the same place, are its own to read (<see cref="Assignments"/>, A4.1): who owns what is never told without them.
/// </summary>
internal sealed class RepositoryJournal(IRepositoryLines lines, ConfiguredTeamBindings configured, Action<string>? tell = null)
    : IRepositoryJournalGateway, ITeamBindings, IInstanceBindings
{
    private const string Source = "the journal of the repositories of the team spaces";
    private const string Stopped = "No repository is read for a team space, and no API is changed or shown to belong to one,";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    /// <summary>The journal of the assignments of the APIs, kept beside this one.</summary>
    internal AssignmentJournal Assignments { get; } = new(lines.Assignments, tell);

    public async Task<SpaceRepositories> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var held = HeldIn(await lines.ReadAsync(cancellationToken).ConfigureAwait(false));
            unread.Forget(Source);
            return held;
        }
        catch (Exception error) when (DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    public async Task RecordAsync(RepositoryDecisionId id, Func<SpaceRepositories, RepositoryDecision> decide, CancellationToken cancellationToken)
    {
        try
        {
            await lines.AppendAsync(id.Text, kept => RepositoryLines.Keep(kept, id) ? null : RepositoryLines.LineOf(id, decide(HeldIn(kept))), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    public async ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new((await ReadAsync(cancellationToken).ConfigureAwait(false)).Owners().ScopesOf(teamSpaceId));

    public async ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken)
    {
        var held = await ReadAsync(cancellationToken).ConfigureAwait(false);
        return held.Owners().Assigning((await AssignmentsAsync(cancellationToken).ConfigureAwait(false)).InForce());
    }

    public Task<ApiAssignments> AssignmentsAsync(CancellationToken cancellationToken) => Assignments.ReadAsync(cancellationToken);

    private SpaceRepositories HeldIn(IReadOnlyList<string> kept) => SpaceRepositories.Of(configured.Owners(), RepositoryLines.DecisionsOf(kept));

    private static bool DoesNotRead(Exception error) => error is IOException or UnauthorizedAccessException or InvalidDataException or DbException;

    private TeamRepositoriesUnreadableException Unreadable(Exception error)
    {
        unread.Tell(Source, error.Message);
        return new TeamRepositoriesUnreadableException(error);
    }
}
