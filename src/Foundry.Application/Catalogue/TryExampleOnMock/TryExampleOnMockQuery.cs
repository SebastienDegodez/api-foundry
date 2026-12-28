using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the trial, on the mock of an API, of one of the reviewed examples of one of its operations (FR-104, FR-105,
/// EP-001-S08), named by the API, the operation and the example, with the values the person changed (P1.5): never an address.
/// </summary>
public sealed record TryExampleOnMockQuery(ApiName Api, string Operation, string Example)
{
    /// <summary>What the person changed in the request of the example; none sends it as it is.</summary>
    public TrialChanges? Changes { get; init; }
}
