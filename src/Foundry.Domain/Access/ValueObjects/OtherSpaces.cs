using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>What the journal of the team spaces does not hold: those born elsewhere, one maybe more than once, and those archived, whatever they come from.</summary>
internal sealed record OtherSpaces(ValueList<TeamSpaceId> BornElsewhere, ArchivedSpaces Archived)
{
    internal static OtherSpaces None { get; } = new([], ArchivedSpaces.None);

    internal OtherSpaces And(IEnumerable<TeamSpaceId> spaces) => this with { BornElsewhere = [.. BornElsewhere, .. spaces] };
}
