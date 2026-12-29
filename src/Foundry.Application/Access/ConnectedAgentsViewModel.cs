using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The agents connected (A6.10), the last to be given its rights first.</summary>
public sealed record ConnectedAgentsViewModel(IReadOnlyList<ConnectedAgentViewModel> Agents);

/// <summary>
/// An agent connected: its identifier, its client, its person, by the name they had when they last gave it its rights, and what it may do; its last
/// activity, at most <see cref="TokenUse.Precision"/> late, none when none was kept or when it is unknown, as what was kept cannot be read.
/// </summary>
public sealed record ConnectedAgentViewModel(string Id, string Client, string Person, AgentRightsViewModel Rights, DateTimeOffset? LastUsedAt, bool LastUseUnknown);

/// <summary>What an agent may do: the only team space it is for, whether it also proposes, and since when.</summary>
public sealed record AgentRightsViewModel(string Space, bool MayPropose, DateTimeOffset GivenAt)
{
    /// <summary>What it administers; none when it was given nothing, or until a day that is over.</summary>
    public AgentAdministrationViewModel? Administration { get; init; }
}

/// <summary>What an agent administers (A6.8): the only API it manages, none when it manages the roles of its space; and the last day it counts, in UTC.</summary>
public sealed record AgentAdministrationViewModel(string? Api, DateOnly LastDay);
