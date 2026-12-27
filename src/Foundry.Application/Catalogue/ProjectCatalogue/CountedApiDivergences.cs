using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The divergences counted of one API in the window (FR-102, EP-001-S10): how many are breaking, how many non-breaking,
/// how many of them its team accepted, and the start of the last hour of counts read. Numbers and a date only. With them,
/// the divergences no team accepted, each dated by the first hour of the window that counted it (EP-001-S21).
/// </summary>
public sealed record CountedApiDivergences(ApiIdentity Api, int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt)
{
    /// <summary>The same divergences, operation by operation (EP-001-S24).</summary>
    public OperationDivergences Operations { get; init; } = OperationDivergences.None;

    /// <summary>Its divergences no team accepted, names only (EP-001-S21).</summary>
    public IReadOnlyList<SeenApiDivergence> Unaccepted { get; init; } = [];
}

/// <summary>The divergences counted of each API, and whether everything they are counted from could be read: when not, some, or an API with traffic, may be missing.</summary>
public sealed record CountedDivergences(IReadOnlyList<CountedApiDivergences> Apis, bool ReadWhole);

/// <summary>
/// A divergence of an API no team accepted (EP-001-S21): its operation, the rule that found it, the part of the call and
/// the field, and the start of the first hour of the window that counted it.
/// </summary>
public sealed record SeenApiDivergence(OperationKey Operation, string Rule, string Part, string Field, DateTimeOffset SeenAt);
