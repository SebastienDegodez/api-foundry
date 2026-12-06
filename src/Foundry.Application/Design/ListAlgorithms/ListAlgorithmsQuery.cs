using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: the algorithm catalogue as a team space sees it, each algorithm with its version and whether the team keeps it on
/// (E1.12, PRD §19 Contexte, zone 2).
/// </summary>
public sealed record ListAlgorithmsQuery(TeamSpaceId TeamSpaceId);
