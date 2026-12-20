using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The contract in force of an API, its name and version, and its text whose only server is the mock of the API (EP-004-S02 Q2).</summary>
public sealed record ClientContractViewModel(ApiIdentity Api, string Content);
