using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Query: the text of the contract of an API imported into Microcks (EP-001-S03), published by Test design.</summary>
public sealed record RetrieveImportedContractTextQuery(ApiIdentity Api);
