namespace Foundry.Domain.Proposal;

/// <summary>
/// What a conformance finding names (E5.5): what the schema allows (<c>S, M, L</c>, <c>number</c>, <c>0.01</c>) and
/// where under the edited value the constraint broke (<c>email</c>, for an object typed as JSON); each empty when
/// there is nothing to name. The entry point words both.
/// </summary>
public sealed record ConformanceDetail(FindingDetail Allowed, FindingDetail Location)
{
    public ConformanceDetail(string? allowed, string? location)
        : this(new FindingDetail(allowed ?? ""), new FindingDetail(location ?? ""))
    {
    }
}
