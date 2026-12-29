using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The page « Connecter un agent »: the agents that wait for the person, the last to ask first, the team spaces they may be connected for, and
/// whether one is already connected.
/// </summary>
public sealed record WaitingAgentsViewModel(ValueList<WaitingAgentViewModel> Agents, ValueList<AgentSpaceViewModel> Spaces, bool HasConnected);

/// <summary>An agent that waits: the client its token was issued to, and when it asked.</summary>
public sealed record WaitingAgentViewModel(string Client, DateTimeOffset AskedAt);

/// <summary>
/// A team space of the person, and what they may give an agent there: to propose, to manage its roles, or to manage one of these APIs, in alphabetical order.
/// </summary>
public sealed record AgentSpaceViewModel(string Id, bool MayPropose, bool ManagesRoles, ValueList<string> ManagedApis);
