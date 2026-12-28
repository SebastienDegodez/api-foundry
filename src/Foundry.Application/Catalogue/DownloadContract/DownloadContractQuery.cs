using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the contract in force of an API of the catalogue as a file, its text unchanged (P1.3).</summary>
public sealed record DownloadContractQuery(ApiName Api);
