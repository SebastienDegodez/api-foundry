using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the contract a proposal is designed from, when its producer gave it (E5.2): the coverage reads its operations,
/// as the CLI does.
/// </summary>
public sealed record RetrieveSourceContractQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
