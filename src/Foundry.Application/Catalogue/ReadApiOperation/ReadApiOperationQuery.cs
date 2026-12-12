using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the page of an API of the catalogue, and of one of its operations when one is named, by its <c>operationId</c> or,
/// for an operation the contract gives none, by its verb and path (<c>GET /entries</c>) (FR-103, FR-105, NFR-03).
/// </summary>
public sealed record ReadApiOperationQuery(ApiName Api, string? Operation);
