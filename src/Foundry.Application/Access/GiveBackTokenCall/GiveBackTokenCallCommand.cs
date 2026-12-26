using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: the token of this call, counted by this pass of the entry point, was not accepted (NFR-A04).</summary>
public sealed record GiveBackTokenCallCommand(PassId Pass, TokenCall Call);
