namespace Foundry.Domain.Design;

/// <summary>
/// An example an APIExamples file of the API already delivers, perhaps corrected by a person: its operation and name, and
/// what it exchanges, its response without its payload. A merge never replaces it, so the mock keeps answering its request.
/// </summary>
public sealed record ExampleInPlace(ExampleKey Key, ExampleExchange Exchange)
{
    /// <summary>The generated example of the same name, exchanging what this one does.</summary>
    internal Example InPlaceOf(Example generated) => new(generated.Heading, new TracedExchange(Exchange, generated.Values()));
}
