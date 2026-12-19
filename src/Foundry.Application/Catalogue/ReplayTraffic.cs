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

/// <summary>
/// An operation by its key (<c>POST /refunds</c>) and the calls every replica counted of it in the window.
/// </summary>
public sealed record OperationCalls(string Operation, int Calls);

/// <summary>
/// A sample of an equivalence class of the calls of an operation (E2.16): the example it writes, its request and its
/// response, the calls of its class, and the algorithm that produced it (<c>traffic.dedup v1</c>, E1.12). Its values
/// travel to the forge only; the catalogue keeps its name and its numbers alone (NFR-02).
/// </summary>
public sealed record TrafficSample(ReplayableExample Example, long Calls, string Algorithm)
{
    /// <summary>
    /// What it writes, its name aside: its operation, its request and its response, joined by control characters that
    /// no JSON text holds unescaped; the key that orders classes of as many calls, and what the print of the samples
    /// reads.
    /// </summary>
    public string Content()
    {
        var (request, response) = (Example.Request, Example.Response);
        // An array, not the params span overload: its inline array would be a generated type outside any namespace.
        var parts = new[]
        {
            Example.Operation,
            string.Join('\u001d', request.Parameters.Select(parameter => parameter.Key + '\u001e' + parameter.Value)),
            string.Join('\u001d', request.Headers.Select(header => header.Key + '\u001e' + header.Value)),
            request.Body,
            response.Status,
            response.MediaType,
            response.Body,
        };
        return string.Join('\u001f', parts);
    }
}
