using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request a person opened to correct a contract, as she previewed it (E1.9, E1.13, E1.15).</summary>
public sealed record RetrieveOpenedContractCorrectionQuery(TeamSpaceId TeamSpaceId, ContractCorrectionId Correction);
