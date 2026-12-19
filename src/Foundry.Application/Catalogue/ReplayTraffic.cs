namespace Foundry.Application.Catalogue;

/// <summary>
/// The traffic of test of a version in force, as a replay reads it (FR-302): the calls of each operation every replica
/// counted in the window (Q2), and the samples of the equivalence classes of its calls, their masked values replaced.
/// </summary>
public sealed record ReplayTraffic(IReadOnlyList<OperationCalls> Calls, IReadOnlyList<TrafficSample> Samples)
{
    /// <summary>No traffic observed.</summary>
    public static ReplayTraffic None { get; } = new([], []);
}

/// <summary>An operation by its key (<c>POST /refunds</c>) and the calls every replica counted of it in the window.</summary>
public sealed record OperationCalls(string Operation, int Calls);

/// <summary>
/// A sample of an equivalence class of the calls of an operation (E2.16): the example it writes, its request and its
/// response, the calls of its class, and the algorithm that produced it (<c>traffic.dedup v1</c>, E1.12). Its values travel
/// to the forge only; the catalogue keeps its name and its numbers alone (NFR-02).
/// </summary>
public sealed record TrafficSample(ReplayableExample Example, long Calls, string Algorithm);
