using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples that may pre-fill the trial of an operation on the mock of its API (FR-104, FR-105, EP-001-S08), first-class
/// collection: the examples of the operation a person reviewed whose request the pass kept, in their order; never one the
/// team's rule accepted, never one without a kept request.
/// </summary>
public sealed class TryableExamples
{
    private readonly IReadOnlyList<TryableExample> examples;

    private TryableExamples(IReadOnlyList<TryableExample> examples)
    {
        this.examples = examples;
    }

    /// <summary>The reviewed examples of this operation that have a kept request.</summary>
    public static TryableExamples Of(ApiExamples delivered, ExampleRequests requests, OperationKey operation) => new(
    [
        .. delivered.ReviewedOf(operation)
            .Select(example => requests.Of(example.Example) is { } request ? new TryableExample(example, request) : null)
            .OfType<TryableExample>(),
    ]);

    /// <summary>Every example to try, in their order.</summary>
    public IReadOnlyList<TryableExample> All => examples;

    /// <summary>The example to try of this name; none when the operation offers none of that name.</summary>
    public TryableExample? Named(string name) => examples.FirstOrDefault(tryable => tryable.Example.Named(name));
}

/// <summary>A reviewed example that pre-fills the trial, and its kept request.</summary>
public sealed record TryableExample(DeliveredApiExample Example, ExampleRequest Request);
