using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a connected agent called Foundry (A6.11), kept apart from the call by the worker of the instance, in this pass.</summary>
public sealed record RecordAgentCallCommand(PassId Pass, PersonAgent Agent, AgentHistoryEntry Entry);
