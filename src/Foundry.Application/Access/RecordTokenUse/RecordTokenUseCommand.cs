using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a personal token opened a call (A6.4), kept apart from the call by the worker of the instance, in this pass.</summary>
public sealed record RecordTokenUseCommand(PassId Pass, TokenUse Use);
