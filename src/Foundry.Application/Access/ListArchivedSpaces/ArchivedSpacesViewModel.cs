using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The team spaces archived now, by identifier, and the decisions, the most recent first.</summary>
public sealed record ArchivedSpacesViewModel(IReadOnlyList<ArchivedSpaceViewModel> Spaces, IReadOnlyList<SpaceArchiveDecisionViewModel> Decisions)
{
    internal static ArchivedSpacesViewModel Of(SpaceArchives archives, SpaceRegister named) => new(
        [.. archives.InForce().Select(archived => ArchivedSpaceViewModel.Of(archived, named))], [.. archives.Journal().Select(SpaceArchiveDecisionViewModel.Of)]);
}

/// <summary>A team space archived: its identifier, the name it is shown under, none when it was given none, and who archived it and when.</summary>
public sealed record ArchivedSpaceViewModel(string Space, string? Name, string Person, DateTimeOffset At)
{
    internal static ArchivedSpaceViewModel Of(SpaceArchiveDecision archived, SpaceRegister named)
    {
        var ((_, space), (person, at)) = archived;
        return new(space.Value, named.NameOf(space)?.Value, person, at);
    }
}

/// <summary>One decision: who, when, which team space, and whether it archived it or restored it.</summary>
public sealed record SpaceArchiveDecisionViewModel(string Person, DateTimeOffset At, string Space, bool Archived)
{
    internal static SpaceArchiveDecisionViewModel Of(SpaceArchiveDecision decision)
    {
        var ((step, space), (person, at)) = decision;
        return new(person, at, space.Value, step == SpaceArchiveStep.Archiving);
    }
}
