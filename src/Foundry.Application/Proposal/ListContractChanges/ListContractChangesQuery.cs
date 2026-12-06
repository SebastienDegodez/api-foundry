using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull requests a team space opened to correct or update a contract (E1.13, PRD §11 Audit).</summary>
public sealed record ListContractChangesQuery(TeamSpaceId TeamSpaceId);
