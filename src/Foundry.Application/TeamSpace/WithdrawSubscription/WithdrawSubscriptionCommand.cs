using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a member of a team space withdraws a subscription of their team (FR-303): at any time, no expiry.</summary>
public sealed record WithdrawSubscriptionCommand(TeamSpaceId TeamSpaceId, SubscriptionSubject Subject);
