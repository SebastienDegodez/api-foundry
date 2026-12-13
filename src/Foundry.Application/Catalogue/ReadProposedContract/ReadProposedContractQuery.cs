using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the proposed contract of an API without contract, as the last pass of the projection kept it (EP-001-S15, FR-107).</summary>
public sealed record ReadProposedContractQuery(ApiName Api);
