using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published query: whether the team space allows Foundry to accept items on its own above its confidence threshold, and
/// that threshold (E4.3, E1.13).
/// </summary>
public sealed record RetrieveAutomaticAcceptanceQuery(TeamSpaceId TeamSpaceId);
