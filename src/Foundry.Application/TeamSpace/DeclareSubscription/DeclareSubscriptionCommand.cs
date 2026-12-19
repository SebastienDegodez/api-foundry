using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a member of a team space declares their team's subscription to an API or one of its operations (FR-303).</summary>
public sealed record DeclareSubscriptionCommand(TeamSpaceId TeamSpaceId, SubscriptionSubject Subject);
