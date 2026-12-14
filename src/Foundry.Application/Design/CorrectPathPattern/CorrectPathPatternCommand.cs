using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Command: a person of the team space corrects one of its path patterns into another of the same shape (E2.12).</summary>
public sealed record CorrectPathPatternCommand(TeamSpaceId TeamSpaceId, PathPatternId Proposed, string Corrected, Decider Decider);
