using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The traffic counted of the API as its card shows it (FR-103, NFR-03, EP-001-S11): how many of the operations of the
/// version in force were observed in the window, out of how many, when the pass counted them, how long ago to the whole
/// minute below, and whether that is strictly beyond the staleness threshold of the instance. A dated fact, never an alert.
/// </summary>
public sealed record ApiTrafficViewModel(int Observed, int Operations, DateTimeOffset CountedAt, TimeSpan Age, bool Stale)
{
    /// <summary>The operations of the API observed in this traffic, seen at <paramref name="now"/>.</summary>
    public static ApiTrafficViewModel Of(OperationsTraffic traffic, DateTimeOffset now, StalenessThreshold threshold)
    {
        var counted = CatalogueVerification.Of(traffic.CountedAt, now);
        return new(traffic.ObservedOperations(), traffic.Operations.Count, traffic.CountedAt, counted.Age.GetValueOrDefault(), counted.IsStaleUnder(threshold));
    }
}

/// <summary>
/// The traffic counted of the operation asked (FR-103, NFR-02, NFR-03, EP-001-S11): whether it was observed in the window,
/// its calls, when the pass counted them, how long ago and whether that is stale; and, once observed, the calls each field
/// of its request the counts cover appears in, zero for one no call carried. Names and numbers only, never a value.
/// </summary>
public sealed record OperationTrafficViewModel(
    bool Observed,
    int Calls,
    DateTimeOffset CountedAt,
    TimeSpan Age,
    bool Stale,
    IReadOnlyList<FieldTrafficViewModel> Fields)
{
    /// <summary>The traffic of this operation, counted at <paramref name="countedAt"/>, seen at <paramref name="now"/>.</summary>
    public static OperationTrafficViewModel Of(OperationTraffic traffic, DateTimeOffset countedAt, DateTimeOffset now, StalenessThreshold threshold)
    {
        var counted = CatalogueVerification.Of(countedAt, now);
        return new(traffic.IsObserved(), traffic.Calls, countedAt, counted.Age.GetValueOrDefault(), counted.IsStaleUnder(threshold),
            [.. traffic.Fields.Select(field => new FieldTrafficViewModel(field.Name, field.Calls))])
        {
            Consumers = [.. traffic.Consumers.Select(consumer => new ConsumerTrafficViewModel(consumer.Service, consumer.Calls))],
            Unidentified = traffic.Unidentified(),
        };
    }

    /// <summary>
    /// The services seen calling the operation in the traffic counted, each with its calls, the most calls first (FR-303,
    /// NFR-02, EP-003-S01): names and numbers only.
    /// </summary>
    public IReadOnlyList<ConsumerTrafficViewModel> Consumers { get; init; } = [];

    /// <summary>The calls of the operation no service was named the caller of, « appelant non identifié » (FR-303).</summary>
    public int Unidentified { get; init; }
}

/// <summary>A field of the request, by its name on the page, and the calls of the operation it appears in.</summary>
public sealed record FieldTrafficViewModel(string Name, int Calls);

/// <summary>A service seen calling the operation, by the name the traffic gave it, and its calls (FR-303).</summary>
public sealed record ConsumerTrafficViewModel(string Service, int Calls);
