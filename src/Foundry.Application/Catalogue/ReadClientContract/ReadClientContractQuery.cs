using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the contract of an API as the catalogue serves it to a typed client's generator (FR-401, EP-004-S02), its only
/// server the address of the mock of the API: the one in force, or the version a lock of Kiota fixes (FR-405, EP-004-S04).
/// </summary>
public sealed record ReadClientContractQuery(ApiName Api)
{
    /// <summary>The version asked; none for the one in force.</summary>
    public ApiVersion? Version { get; init; }
}
