using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Command: a person of the team space confirms one of its path patterns as proposed (E2.12).</summary>
public sealed record ConfirmPathPatternCommand(TeamSpaceId TeamSpaceId, PathPatternId Pattern, Decider Decider);
