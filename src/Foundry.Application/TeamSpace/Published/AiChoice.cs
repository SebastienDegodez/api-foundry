using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>Published read model: the AI provider a team space chose, none when it allows no AI (E4.5, AI disabled by default).</summary>
public sealed record AiChoice(AiProvider? Provider);
