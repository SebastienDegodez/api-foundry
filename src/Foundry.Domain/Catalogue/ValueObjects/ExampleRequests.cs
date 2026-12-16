namespace Foundry.Domain.Catalogue;

/// <summary>
/// The requests of the examples of an API the pass of the catalogue kept (FR-104, FR-105, EP-001-S08), first-class
/// collection: one request per example of an operation, the first one kept when Microcks gives two of the same name.
/// </summary>
public sealed class ExampleRequests
{
    private readonly IReadOnlyDictionary<ExampleOfOperation, ExampleRequest> requests;

    private ExampleRequests(IReadOnlyDictionary<ExampleOfOperation, ExampleRequest> requests)
    {
        this.requests = requests;
    }

    /// <summary>No request kept.</summary>
    public static ExampleRequests None { get; } = new(new Dictionary<ExampleOfOperation, ExampleRequest>());

    /// <summary>These requests, each of its example.</summary>
    public static ExampleRequests Of(IEnumerable<KeyValuePair<ExampleOfOperation, ExampleRequest>> kept) =>
        new(kept.DistinctBy(request => request.Key).ToDictionary(request => request.Key, request => request.Value));

    /// <summary>The request of this example; none when none was kept for it.</summary>
    public ExampleRequest? Of(ExampleOfOperation example) => requests.GetValueOrDefault(example);
}
