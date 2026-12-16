using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: try, on the mock of its API, an operation pre-filled by one of its reviewed examples (FR-104, FR-105,
/// EP-001-S08): the API by its name, the operation as its page names it, the example by its name. Neither an address nor a
/// body: the mock of the API is the only target, and the request is the one the example gives, read only.
/// </summary>
public sealed record TryExampleOnMockQuery(ApiName Api, string Operation, string Example);
