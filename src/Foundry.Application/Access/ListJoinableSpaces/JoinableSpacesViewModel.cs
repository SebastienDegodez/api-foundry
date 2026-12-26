using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The team spaces a person may ask to join, by identifier, and the address their request carries: none, and no space, when their provider does
/// not say that it verified it.
/// </summary>
public sealed record JoinableSpacesViewModel(string? Address, IReadOnlyList<JoinableSpaceViewModel> Spaces);

/// <summary>One team space: its identifier, the name it is shown under, none when it was given none, and the last request of the person for it. Nothing of what it holds.</summary>
public sealed record JoinableSpaceViewModel(string Space, string? DisplayName, MyJoinRequestViewModel? Request)
{
    internal static JoinableSpaceViewModel Of(TeamSpaceId space, SpaceName? name, MyJoinRequestViewModel? last) => new(space.Value, name?.Value, last);
}

/// <summary>The last request of the person for a team space: the one that waits, by the identifier that takes it back, the one refused, or the one that closed when the space was archived.</summary>
public sealed record MyJoinRequestViewModel(Guid Id, JoinStanding Standing)
{
    internal static MyJoinRequestViewModel? Of(JoinEntry? last) => last?.Standing is { } standing ? new(last.Change.Request.Id.Value, standing) : null;

    internal static MyJoinRequestViewModel ClosedOf(JoinEntry last) => new(last.Change.Request.Id.Value, JoinStanding.Closed);
}
