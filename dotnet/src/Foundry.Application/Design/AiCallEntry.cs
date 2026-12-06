using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>An AI call kept in a team space's journal, with the time it was kept.</summary>
public sealed record AiCallEntry(TeamSpaceId TeamSpaceId, DateTimeOffset At, AiCalled Call);
