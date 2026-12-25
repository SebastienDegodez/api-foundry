using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The team spaces the person may choose among, by identifier; whether they may create and rename them; the name of those that
/// have one; then, for who may, the decisions that created and named them, the most recent first.
/// </summary>
public sealed record TeamSpacesViewModel(
    IReadOnlyList<string> Spaces, bool Manageable, IReadOnlyList<SpaceNameViewModel> Names, IReadOnlyList<SpaceDecisionViewModel> Decisions)
{
    /// <summary>What an administrator of the instance reads.</summary>
    internal static TeamSpacesViewModel OfTheInstance(SpaceRegister register) =>
        Of(register.Spaces, register) with { Manageable = true, Decisions = [.. register.Journal().Select(SpaceDecisionViewModel.Of)] };

    /// <summary>What a member reads: their own spaces and their names, no decision.</summary>
    internal static TeamSpacesViewModel OfAMember(IEnumerable<TeamSpaceId> theirs, SpaceRegister register) =>
        Of([.. theirs.OrderBy(space => space.Value, StringComparer.Ordinal)], register);

    private static TeamSpacesViewModel Of(IReadOnlyList<TeamSpaceId> spaces, SpaceRegister register) =>
        new([.. spaces.Select(space => space.Value)], Manageable: false,
            [.. spaces.SelectMany(space => register.NameOf(space) is { } name ? [new SpaceNameViewModel(space.Value, name.Value)] : Array.Empty<SpaceNameViewModel>())], []);
}

/// <summary>The name a team space is shown under.</summary>
public sealed record SpaceNameViewModel(string Space, string Name);

/// <summary>One decision: who, when, about which space, whether it created it, the name replaced, none before the first one, and the new one.</summary>
public sealed record SpaceDecisionViewModel(string Person, DateTimeOffset At, string Space, bool Created, string? From, string To)
{
    internal static SpaceDecisionViewModel Of(RecordedSpaceDecision recorded)
    {
        var ((step, (space, name)), trace) = recorded.Decision;
        return new(trace.Person, trace.At, space.Value, step == SpaceStep.Creation, recorded.Replaced?.Value, name.Value);
    }
}
