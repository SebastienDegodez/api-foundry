namespace Foundry.Domain.Proposal;

/// <summary>
/// One constraint of the contract an edited value breaks (E5.5): its reason and its <see cref="ConformanceDetail"/>,
/// what the schema allows and where under the value.
/// </summary>
public sealed record ConformanceFinding(ConformanceReason Reason, ConformanceDetail Detail)
{
    public ConformanceFinding(ConformanceReason reason, string? allowed)
        : this(reason, new ConformanceDetail(allowed, ""))
    {
    }

    public ConformanceFinding(ConformanceReason reason, string? allowed, string? location)
        : this(reason, new ConformanceDetail(allowed, location))
    {
    }
}
