using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Who has a right on an API and why: those with a role in the team space, then those who were only given the API.</summary>
public sealed record ExplainedApiRightsViewModel(string Space, string Api, IReadOnlyList<ExplainedApiRightViewModel> Rights);

/// <summary>
/// A group or a person: their role in the team space, their right on the API, and who gave it on this API; none when it comes
/// from the role. Without a role, they were only given the API: the right counts when one of the groups of the person has a role.
/// </summary>
public sealed record ExplainedApiRightViewModel(RoleHolderKind Kind, string Name, SpaceRole? Role, ApiRight Right, GivenByViewModel? Given)
{
    internal static ExplainedApiRightViewModel Of(ExplainedRight explained) => new(
        RoleHolderKinds.Of(explained.Holder), explained.Holder.Value, explained.Origin.Role, explained.Right,
        explained.Origin.Exception is { } given ? new GivenByViewModel(given.Trace.Person, given.Trace.At) : null);
}

/// <summary>Who gave a right on a single API, and when.</summary>
public sealed record GivenByViewModel(string Person, DateTimeOffset At);
