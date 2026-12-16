using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples of an operation that pre-fill its trial on the mock of its API (FR-104, FR-105, EP-001-S08), first-class
/// collection: those a person reviewed whose request the pass kept, in their order; never one the team's rule accepted,
/// marked « non relu », nor one whose request was not kept.
/// </summary>
public sealed record TryableExamples
{
    private readonly ValueList<TryableExample> examples;

    private TryableExamples(ValueList<TryableExample> examples)
    {
        this.examples = examples;
    }

    /// <summary>The examples of this operation a person reviewed, each with the request kept of it.</summary>
    public static TryableExamples Of(ApiExamples examples, ExampleRequests requests, OperationKey operation) =>
        new([.. examples.ReviewedOf(operation).SelectMany(reviewed => TryableExample.Of(reviewed, requests))]);

    /// <summary>Every example that pre-fills the trial, in their order.</summary>
    public IReadOnlyList<TryableExample> All => examples;

    /// <summary>The example of that name; none when no example of that name pre-fills the trial.</summary>
    public TryableExample? Named(string name) => examples.FirstOrDefault(example => example.Example.Example.Name == name);
}

/// <summary>An example a person reviewed and its request, which pre-fills the trial, read only.</summary>
public sealed record TryableExample(DeliveredApiExample Example, ExampleRequest Request)
{
    /// <summary>This example with its request kept; none when none is.</summary>
    public static IEnumerable<TryableExample> Of(DeliveredApiExample reviewed, ExampleRequests requests) =>
        requests.Of(reviewed.Example) is { } request ? [new TryableExample(reviewed, request)] : [];
}
