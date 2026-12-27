using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The team spaces of the instance (A2.2): what the entries of their journal, in the order they were recorded, created and
/// named, and those born elsewhere: from a group, a role, a folder, the settings or the work kept under them. An identifier names
/// one space for ever, archived or not; its name changes.
/// </summary>
public sealed class SpaceRegister
{
    private readonly SpaceEntries entries;
    private readonly OtherSpaces others;

    private SpaceRegister(SpaceEntries entries, OtherSpaces others)
    {
        this.entries = entries;
        this.others = others;
    }

    /// <summary>Every space known and not archived, each once, by identifier.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces =>
        [.. entries.Spaces.Concat(others.BornElsewhere).Distinct().Where(space => !others.Archived.Contain(space)).OrderBy(space => space.Value, StringComparer.Ordinal)];

    /// <summary>Whether a space bears this identifier; refused with <see cref="SpaceArchivedException"/> when it is archived, since nothing is decided in it.</summary>
    public bool Know(TeamSpaceId space)
    {
        others.Archived.RequireOpen(space);
        return Spaces.Contains(space);
    }

    /// <summary>The entries of the journal this Foundry does not apply.</summary>
    public IReadOnlyList<UnappliedSpaceEntry> Unapplied => entries.Unapplied;

    /// <summary>The spaces the entries of the journal name.</summary>
    public static SpaceRegister Of(SpaceEntries entries) => new(entries, OtherSpaces.None);

    /// <summary>The same register, which knows these spaces too.</summary>
    public SpaceRegister And(IEnumerable<TeamSpaceId> spaces) => new(entries, others.And(spaces));

    /// <summary>The same register, which knows what was archived.</summary>
    public SpaceRegister Archiving(ArchivedSpaces archived) => new(entries, others with { Archived = archived });

    /// <summary>The name this space is shown under; none before one was given.</summary>
    public SpaceName? NameOf(TeamSpaceId space) => NameAfter(entries.Decisions, space);

    /// <summary>The decisions, the most recent first, each with the name it replaced.</summary>
    public IReadOnlyList<RecordedSpaceDecision> Journal() =>
        [.. entries.Decisions.Select((decision, rank) => new RecordedSpaceDecision(decision, NameAfter(entries.Decisions.Take(rank), decision.Change.Named.Space))).Reverse()];

    /// <summary>
    /// The identifier of every space the journal names and every name it ever gave one, present or past, each once; none when an
    /// entry is not applied, since it may hold a name nobody can tell.
    /// </summary>
    public IReadOnlyList<string>? NamesEverGiven() => entries.Unapplied.Count > 0
        ? null
        : [.. entries.Decisions.Select(decision => decision.Change.Named).SelectMany(named => new[] { named.Space.Value, named.Name.Value }).Distinct()];

    /// <summary>The decision that creates this space; refused as <see cref="Admit"/> says.</summary>
    public SpaceDecision Create(NamedSpace space, RoleTrace trace)
    {
        var created = new SpaceDecision(new SpaceChange(SpaceStep.Creation, space), trace);
        Admit(created);
        return created;
    }

    /// <summary>
    /// The decision that gives this space its name, no decision when it has it already; refused with
    /// <see cref="SpaceUnknownException"/> when no space has its identifier, and as <see cref="Know"/> says.
    /// </summary>
    public SpaceDecision? Rename(NamedSpace space, RoleTrace trace)
    {
        if (!Know(space.Space))
        {
            throw new SpaceUnknownException(space.Space);
        }

        return NameOf(space.Space) == space.Name ? null : new SpaceDecision(new SpaceChange(SpaceStep.Renaming, space), trace);
    }

    /// <summary>
    /// Refuses, with <see cref="SpaceIdentifierTakenException"/>, to create a space whose identifier is taken, and with
    /// <see cref="SpaceJournalDamagedException"/> one whose identifier may be: asked again under the lock of the journal, so that of
    /// two administrators who create it at once the second is refused.
    /// </summary>
    public void Admit(SpaceDecision decision)
    {
        if (decision.Change.Step == SpaceStep.Creation)
        {
            RequireFree(decision.Change.Named.Space);
        }
    }

    private void RequireFree(TeamSpaceId space)
    {
        if (Spaces.Concat(others.Archived.EverArchived).Contains(space))
        {
            throw new SpaceIdentifierTakenException();
        }

        if (entries.HoldsUntold)
        {
            throw new SpaceJournalDamagedException();
        }
    }

    private static SpaceName? NameAfter(IEnumerable<SpaceDecision> decisions, TeamSpaceId space) =>
        decisions.LastOrDefault(decision => decision.Change.Named.Space == space)?.Change.Named.Name;
}
