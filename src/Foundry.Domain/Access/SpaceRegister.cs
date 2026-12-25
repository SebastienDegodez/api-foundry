using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The team spaces of the instance (A2.2): what the decisions of their journal, in the order they were recorded, created and
/// named, and those born elsewhere: from a group, a role, a folder or the settings. An identifier names one space for ever; its
/// name changes.
/// </summary>
public sealed class SpaceRegister
{
    private readonly IReadOnlyList<SpaceDecision> decisions;
    private readonly IReadOnlyList<TeamSpaceId> bornElsewhere;

    private SpaceRegister(IEnumerable<SpaceDecision> decisions, IEnumerable<TeamSpaceId> bornElsewhere)
    {
        this.decisions = [.. decisions];
        this.bornElsewhere = [.. bornElsewhere];
    }

    /// <summary>Every space known, each once, by identifier.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces =>
        [.. decisions.Select(decision => decision.Change.Named.Space).Concat(bornElsewhere).Distinct().OrderBy(space => space.Value, StringComparer.Ordinal)];

    /// <summary>The spaces these decisions, in the order they were recorded, created or named.</summary>
    public static SpaceRegister Of(IEnumerable<SpaceDecision> decisions) => new(decisions, []);

    /// <summary>The same register, which knows these spaces too.</summary>
    public SpaceRegister And(IEnumerable<TeamSpaceId> spaces) => new(decisions, spaces);

    /// <summary>The name this space is shown under; none before one was given.</summary>
    public SpaceName? NameOf(TeamSpaceId space) => NameAfter(decisions, space);

    /// <summary>The decisions, the most recent first, each with the name it replaced.</summary>
    public IReadOnlyList<RecordedSpaceDecision> Journal() =>
        [.. decisions.Select((decision, rank) => new RecordedSpaceDecision(decision, NameAfter(decisions.Take(rank), decision.Change.Named.Space))).Reverse()];

    /// <summary>The decision that creates this space; refused with <see cref="SpaceIdentifierTakenException"/> when a space has its identifier.</summary>
    public SpaceDecision Create(NamedSpace space, RoleTrace trace)
    {
        var created = new SpaceDecision(new SpaceChange(SpaceStep.Creation, space), trace);
        Admit(created);
        return created;
    }

    /// <summary>
    /// The decision that gives this space its name, no decision when it has it already; refused with
    /// <see cref="SpaceUnknownException"/> when no space has its identifier.
    /// </summary>
    public SpaceDecision? Rename(NamedSpace space, RoleTrace trace)
    {
        if (!Spaces.Contains(space.Space))
        {
            throw new SpaceUnknownException(space.Space);
        }

        return NameOf(space.Space) == space.Name ? null : new SpaceDecision(new SpaceChange(SpaceStep.Renaming, space), trace);
    }

    /// <summary>
    /// Refuses, with <see cref="SpaceIdentifierTakenException"/>, to create a space whose identifier is taken: asked again under
    /// the lock of the journal, so that of two administrators who create it at once the second is refused.
    /// </summary>
    public void Admit(SpaceDecision decision)
    {
        if (decision.Change.Step == SpaceStep.Creation && Spaces.Contains(decision.Change.Named.Space))
        {
            throw new SpaceIdentifierTakenException();
        }
    }

    private static SpaceName? NameAfter(IEnumerable<SpaceDecision> decisions, TeamSpaceId space) =>
        decisions.LastOrDefault(decision => decision.Change.Named.Space == space)?.Change.Named.Name;
}
