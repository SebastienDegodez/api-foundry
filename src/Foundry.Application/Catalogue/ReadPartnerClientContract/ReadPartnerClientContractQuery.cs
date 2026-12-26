using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the contract of an API open to the partner company of the person, as a typed client is generated from it (FR-601,
/// FR-607, FR-401, EP-006-S10): the open part alone, its only server the mock of the company.
/// </summary>
public sealed record ReadPartnerClientContractQuery(ApiName Api)
{
    /// <summary>The version a lock of Kiota fixes; none for the one the company reads.</summary>
    public ApiVersion? Version { get; init; }
}
