using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request that would update an API's contract to its traffic, asked for by a person (E2.10, E2.13).</summary>
public sealed record PreviewContractUpdateQuery(TeamSpaceId TeamSpaceId, ApiIdentity Api, Reviewer Author);
