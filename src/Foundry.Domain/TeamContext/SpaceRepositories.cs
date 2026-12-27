using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The repositories of the team spaces of the instance (A2.8), whatever they come from: those its settings bind and those the
/// decisions of an administrator attach. Both weigh the same: the narrowest binding tells who owns a repository, and a repository
/// nothing binds is neither read nor written.
/// </summary>
public sealed class SpaceRepositories
{
    private readonly RepositoryOwners configured;
    private readonly RepositoryDecisions decisions;

    private SpaceRepositories(RepositoryOwners configured, RepositoryDecisions decisions)
    {
        this.configured = configured;
        this.decisions = decisions;
    }

    /// <summary>What the settings bind and what the decisions attach.</summary>
    public static SpaceRepositories Of(RepositoryOwners configured, RepositoryDecisions decisions) => new(configured, decisions);

    /// <summary>The same repositories, those of the spaces archived still noted but without effect until they are restored (A2.2).</summary>
    public SpaceRepositories Archiving(ArchivedSpaces archived) => new(configured.Archiving(archived), decisions);

    /// <summary>Every binding in force.</summary>
    public RepositoryOwners Owners() => configured.And(decisions.InForce.Select(attached => attached.Binding()));

    /// <summary>Every binding in force once this repository is detached from this space (A4.2).</summary>
    public RepositoryOwners OwnersWithout(SpaceRepository detached) =>
        configured.And(decisions.InForce.Where(attached => !detached.IsThatOf(attached)).Select(attached => attached.Binding()));

    /// <summary>What this team space holds, or holds again once it is restored: first what the settings bind, in their order, then what was attached, by name.</summary>
    public IReadOnlyList<HeldRepository> HeldBy(TeamSpaceId space) =>
    [
        .. configured.NotedOf(space).Select(scope => new HeldRepository(scope, Configured: true)),
        .. decisions.InForce
            .Where(attached => attached.Space == space && !configured.Name(attached))
            .OrderBy(attached => attached.Repository.Compared, StringComparer.Ordinal)
            .Select(attached => new HeldRepository(attached.Binding().Scope, Configured: false)),
    ];

    /// <summary>The repositories this team space holds by name and owns with other spaces, by name.</summary>
    public IReadOnlyList<SharedRepository> SharedBy(TeamSpaceId space)
    {
        var owners = Owners();
        return
        [
            .. HeldBy(space).Select(held => held.Scope.Repository()).OfType<RepositoryName>()
                .Select(repository => new SharedRepository(repository, [.. owners.OwnerOf(repository).Teams.Where(team => team != space)]))
                .Where(shared => shared.With.Count > 0)
                .OrderBy(shared => shared.Repository.Compared, StringComparer.Ordinal),
        ];
    }

    /// <summary>The decisions about this team space, the most recent first.</summary>
    public IReadOnlyList<RepositoryDecision> JournalOf(TeamSpaceId space) => decisions.Of(space);

    /// <summary>How many decisions there are.</summary>
    internal int DecisionCount => decisions.Count;

    /// <summary>Whether one of these repositories was attached or detached after the first <paramref name="since"/> decisions.</summary>
    internal bool Decided(IReadOnlyCollection<RepositoryName> repositories, int since) => decisions.Decided(repositories, since);

    /// <summary>The team spaces that hold a repository, or once held one attached here.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesEverHolding() => [.. configured.TeamSpaces.Union(decisions.EverAttached.Select(attached => attached.Space))];

    /// <summary>The repositories bound by name, and those once attached here: names of the company, even once detached (FR-607).</summary>
    public IReadOnlyList<RepositoryName> RepositoriesEverHeld() => [.. configured.Repositories.Union(decisions.EverAttached.Select(attached => attached.Repository))];

    /// <summary>
    /// The decision that attaches this repository. Refused with <see cref="SpaceArchivedException"/> when the space is archived, with <see cref="RepositoryAlreadyAttachedException"/> when the space holds
    /// it by name, and, unless the person read their names and confirmed, with <see cref="RepositoryAttachedElsewhereException"/>
    /// when other spaces own it as narrowly, or <see cref="RepositoryCoveredElsewhereException"/> when they would lose its APIs, then with
    /// <see cref="RepositoryNotedByArchivedException"/> when archived spaces still note it, since one of them may be restored (A2.2).
    /// </summary>
    public RepositoryDecision Attach(SpaceRepository asked, ConfirmedSpaces confirmed, RepositoryTrace trace)
    {
        var owners = Owners();
        owners.Archived.RequireOpen(asked.Space);
        if (owners.Name(asked))
        {
            throw new RepositoryAlreadyAttachedException(asked);
        }

        RequireConfirmed(asked, confirmed.Missing(owners.OwnerOf(asked.Repository).Teams, asked.Space), owners);
        RequireReturnsRead(asked, confirmed, owners.OnceRestored());
        return new RepositoryDecision(new RepositoryChange(RepositoryStep.Attachment, asked), trace);
    }

    /// <summary>
    /// The decision that detaches this repository. Refused with <see cref="SpaceArchivedException"/> when the space is archived, with <see cref="RepositoryBoundByConfigurationException"/> when the
    /// settings bind it by name, since they alone take it off, and with <see cref="RepositoryNotAttachedException"/> when nothing
    /// attaches it.
    /// </summary>
    public RepositoryDecision Detach(SpaceRepository asked, RepositoryTrace trace)
    {
        configured.Archived.RequireOpen(asked.Space);
        if (configured.Name(asked))
        {
            throw new RepositoryBoundByConfigurationException(asked);
        }

        return decisions.InForce.Any(asked.IsThatOf)
            ? new RepositoryDecision(new RepositoryChange(RepositoryStep.Detachment, asked), trace)
            : throw new RepositoryNotAttachedException(asked);
    }

    private static void RequireReturnsRead(SpaceRepository asked, ConfirmedSpaces confirmed, RepositoryOwners archived)
    {
        var unread = confirmed.Missing(archived.OwnerOf(asked.Repository).Teams, asked.Space);
        if (unread.Count > 0)
        {
            throw new RepositoryNotedByArchivedException(unread, archived.Name(asked.Repository));
        }
    }

    private static void RequireConfirmed(SpaceRepository asked, IReadOnlyList<TeamSpaceId> unread, RepositoryOwners owners)
    {
        if (unread.Count == 0)
        {
            return;
        }

        throw owners.Name(asked.Repository)
            ? new RepositoryAttachedElsewhereException(asked.Repository, unread)
            : new RepositoryCoveredElsewhereException(asked.Repository, unread);
    }
}
