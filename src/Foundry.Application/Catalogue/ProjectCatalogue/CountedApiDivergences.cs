using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The divergences counted of one API in the window (FR-102, EP-001-S10): how many are breaking, how many non-breaking,
/// how many of them its team accepted, and the start of the last hour of counts read. Numbers and a date only.
/// </summary>
public sealed record CountedApiDivergences(ApiIdentity Api, int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt)
{
    /// <summary>The same divergences, operation by operation (EP-001-S24).</summary>
    public OperationDivergences Operations { get; init; } = OperationDivergences.None;
}
