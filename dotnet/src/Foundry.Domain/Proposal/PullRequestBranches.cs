using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

public sealed record PullRequestBranches(RepositoryBranch Base, BranchName Head);
