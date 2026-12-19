using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The traffic samples a replay writes for one operation the version proposed touches (FR-302, Q2, Q3): their names, at
/// most <see cref="TrafficSampleCap.Most"/>, and the calls they represent, those every replica counted of the operation
/// in the window. No call is no traffic observed: then no sample. Names and numbers only, never a value (NFR-02).
/// </summary>
public sealed record SampledOperation(OperationKey Operation, SampledCalls Sampled)
{
    /// <summary>
    /// The samples of this operation, named after their rank and the calls of their class, <c>trafic-1-400-appels</c>…, in
    /// the order <paramref name="chosen"/> gives them,
    /// representing the calls every replica counted; when the counts are behind (counted every 10 minutes), at least
    /// the calls of the classes sampled. Calls beyond what a count holds are refused (<see cref="OverflowException"/>),
    /// never wrapped.
    /// </summary>
    public static SampledOperation Of(OperationKey operation, IReadOnlyList<long> chosen, int counted) =>
        new(operation, new SampledCalls(
            chosen.Select((calls, rank) => ReplayNames.OfSample(rank + 1, calls)).ToValueList(),
            checked((int)Math.Max(counted, chosen.Sum()))));

    /// <summary>The examples it writes, by operation and name.</summary>
    public IEnumerable<ExampleOfOperation> Examples() => Sampled.Names.Select(name => new ExampleOfOperation(Operation, name));

    /// <summary>Whether no call of the operation was observed in the window: « pas de trafic observé ».</summary>
    public bool IsUnobserved() => Sampled.Calls == 0;
}

/// <summary>The names of the samples of an operation, and the calls they represent.</summary>
public sealed record SampledCalls(ValueList<string> Names, int Calls);
