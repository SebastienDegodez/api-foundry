using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Who decided on an evolution: the team space that owned the API then, and the person, when.</summary>
public sealed record DecidingTeam(TeamSpaceId Space, DecisionStamp Stamp);
