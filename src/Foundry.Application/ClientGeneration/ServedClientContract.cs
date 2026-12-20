using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>The contract served: the name and version of the API, and its text, whose only server is the mock of the API.</summary>
public sealed record ServedClientContract(ApiIdentity Api, string Content);
