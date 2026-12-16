using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The requests of the examples of an API, by example (FR-104, EP-001-S08), first-class collection: those the pass of the
/// catalogue keeps are the requests of the examples a person reviewed and a merged pull request delivered, never one the
/// team's rule accepted.
/// </summary>
public sealed record ExampleRequests
{
    private readonly ValueList<RequestOfExample> requests;

    private ExampleRequests(ValueList<RequestOfExample> requests)
    {
        this.requests = requests;
    }

    /// <summary>No request.</summary>
    public static ExampleRequests None { get; } = new([]);

    /// <summary>These requests, in their order.</summary>
    public static ExampleRequests Of(IEnumerable<RequestOfExample> requests) => new(requests.ToValueList());

    /// <summary>Every request, in their order.</summary>
    public IReadOnlyList<RequestOfExample> All => requests;

    /// <summary>The requests of the examples a person reviewed among those delivered: never one of the team's rule, nor one of an example not delivered.</summary>
    public ExampleRequests ReviewedIn(ApiExamples examples) => new([.. requests.Where(request => examples.IsReviewed(request.Example))]);

    /// <summary>The request of this example; none when none is held.</summary>
    public ExampleRequest? Of(ExampleOfOperation example) => requests.FirstOrDefault(request => request.Example == example)?.Request;
}
