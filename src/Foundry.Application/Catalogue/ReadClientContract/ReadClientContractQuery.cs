using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the contract in force of an API as the catalogue serves it to a typed client's generator (FR-401, EP-004-S02),
/// its only server the address of the mock of the API.
/// </summary>
public sealed record ReadClientContractQuery(ApiName Api);
