using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request a person opened to update an API's contract to its traffic, as she previewed it (E2.10, E1.13).</summary>
public sealed record RetrieveOpenedContractUpdateQuery(TeamSpaceId TeamSpaceId, ContractUpdateId Update);
