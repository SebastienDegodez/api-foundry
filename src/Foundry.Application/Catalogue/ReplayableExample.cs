using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An example Microcks imported for a version of an API, as a replay writes it again for the next version (FR-302): its
/// operation by its key (<c>POST /refunds</c>), its name, its request and its response as Microcks holds them. Its values
/// travel from Microcks to the forge only; the catalogue keeps its name alone (NFR-02).
/// </summary>
public sealed record ReplayableExample(string Operation, string Example, ReplayedRequest Request, ReplayedResponse Response)
{
    /// <summary>Which example of which operation it is.</summary>
    public ExampleOfOperation ExampleOf() => new(new OperationKey(Operation), Example);
}

/// <summary>
/// The request of an example as Microcks holds it: its parameters (those of its path and of its query string) and headers by
/// name, in their order, and its body as text, empty when none.
/// </summary>
public sealed record ReplayedRequest(IReadOnlyList<KeyValuePair<string, string>> Parameters, IReadOnlyList<KeyValuePair<string, string>> Headers, string Body);

/// <summary>
/// The response of an example as Microcks holds it: its status as text (<c>201</c>), its media type, empty when none, its
/// headers by name, in their order, and its body as text, empty when none.
/// </summary>
public sealed record ReplayedResponse(string Status, string MediaType, IReadOnlyList<KeyValuePair<string, string>> Headers, string Body);
