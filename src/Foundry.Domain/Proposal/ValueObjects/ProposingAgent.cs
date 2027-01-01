namespace Foundry.Domain.Proposal;

/// <summary>The agent that proposes, by the name of the person who connected it and by its program.</summary>
public sealed record ProposingAgent(string Person, string Client);
