using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query (CQS: Foundry keeps nothing of it): try an example of an operation on the mock of its API, by the name of the API,
/// of the operation (its <c>operationId</c>, else its verb and path) and of the example (FR-104, FR-105, EP-001-S08). Neither
/// an address nor a body: the request is the one of the example, and the target the mock of the API the last pass kept.
/// </summary>
public sealed record TryExampleOnMockQuery(ApiName Api, string Operation, string Example);
