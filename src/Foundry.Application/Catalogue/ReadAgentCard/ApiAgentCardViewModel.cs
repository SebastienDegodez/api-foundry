using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The agent that serves an API as its page shows it: the team that declared it, its card, none when none is published, and, for a person of
/// that team alone, the file that is not published and what to correct in it.
/// </summary>
public sealed record ApiAgentCardViewModel(ApiOwner Owner, AgentCardViewModel? Card, RefusedAgentCard? Refused);

/// <summary>What a card says of its agent, and when it last changed; no date when the forge told none.</summary>
public sealed record AgentCardViewModel(
    string Name,
    string Description,
    string Version,
    IReadOnlyList<AgentSkill> Skills,
    IReadOnlyList<AgentAddress> Addresses,
    IReadOnlyList<AgentScheme> Schemes,
    DateTimeOffset? ChangedAt)
{
    internal static AgentCardViewModel Of(AgentCard card, DateTimeOffset? changedAt) =>
        new(card.Name, card.Description, card.Version, card.Skills, card.Addresses, card.Schemes, changedAt);
}
