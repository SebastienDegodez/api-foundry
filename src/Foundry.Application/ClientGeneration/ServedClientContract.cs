using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The contract served: the name and version of the API, its text, whose only server is the mock of the API, and its
/// operations that carry an <c>operationId</c>, with the filter of Kiota of each (EP-004-S04).
/// </summary>
public sealed record ServedClientContract(ApiIdentity Api, string Content, ClientOperations Operations);
