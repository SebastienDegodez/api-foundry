namespace Foundry.Domain.Access;

/// <summary>An agent: a program, for one person (A6.5). The same program of another person is another agent.</summary>
public sealed record PersonAgent(PersonId Person, AgentClient Client);
