namespace Foundry.Application.Design.Published;

/// <summary>
/// Read model of <see cref="IDesignTrafficSamples"/>: a sample of an equivalence class, its operation (<c>POST
/// /refunds</c>), its name, the calls of its class and the algorithm that produced it, then its request and its
/// response as text.
/// </summary>
public sealed record PublishedTrafficSample(string Operation, string Name, long Calls, string Algorithm, PublishedSampleRequest Request, PublishedSampleResponse Response);

/// <summary>
/// The request of a sample: its path and query parameters by name, as text, and its body, empty when none. No header: a
/// sample gives none of the headers of the traffic, neither <c>Authorization</c> nor <c>Cookie</c> (NFR-02).
/// </summary>
public sealed record PublishedSampleRequest(IReadOnlyList<KeyValuePair<string, string>> Parameters, string Body);

/// <summary>
/// The response of a sample: its status, its media type, empty when none, and its body, empty when none.
/// </summary>
public sealed record PublishedSampleResponse(string Status, string MediaType, string Body);
