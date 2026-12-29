using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: the calls of the agents kept long enough are forgotten (A6.11), by the instance, in this pass.</summary>
public sealed record ForgetAgentCallsCommand(PassId Pass);
