using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: what the owner team of an API may still mask in one of its operations, named by its verb and path (FR-602).</summary>
public sealed record ReadMaskablePartsQuery(ApiName Api, OperationKey Operation);
