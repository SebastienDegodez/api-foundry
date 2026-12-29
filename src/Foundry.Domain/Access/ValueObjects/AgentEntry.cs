namespace Foundry.Domain.Access;

/// <summary>A line of the journal of the agents.</summary>
public sealed record AgentEntry(PersonAgent Agent, AgentMoment Moment);
