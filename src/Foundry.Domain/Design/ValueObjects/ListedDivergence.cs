using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One divergence listed: where it is, the rule that found it, its tally (E2.9).</summary>
public sealed record ListedDivergence(DivergenceKey Key, DivergenceTally Tally)
{
    /// <summary>The count of this divergence of that operation: its calls (FR-102).</summary>
    internal KeyValuePair<ICountedTraffic, CallCount> Counted(OperationKey operation) =>
        KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(operation, Key), new CallCount(Tally.Calls()));
}
