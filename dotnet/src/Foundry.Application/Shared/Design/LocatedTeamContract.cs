using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// One contract of a team space and, when it was read in the team's repository, that repository and its branch (E1.9,
/// E2.4).
/// </summary>
public sealed record LocatedTeamContract(TeamContract Contract, RepositoryBranch? Branch);
