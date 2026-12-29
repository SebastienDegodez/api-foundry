using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a call of an agent was served (A6.10), kept apart from the call by the worker of the instance, in this pass.</summary>
public sealed record RecordAgentUseCommand(PassId Pass, AgentUse Use);
