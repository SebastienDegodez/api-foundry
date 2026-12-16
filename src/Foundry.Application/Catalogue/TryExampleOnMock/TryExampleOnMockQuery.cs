using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the trial, on the mock of an API, of one of the reviewed examples of one of its operations (FR-104, FR-105,
/// EP-001-S08), named by the API, the operation and the example; never an address nor a body.
/// </summary>
public sealed record TryExampleOnMockQuery(ApiName Api, string Operation, string Example);
