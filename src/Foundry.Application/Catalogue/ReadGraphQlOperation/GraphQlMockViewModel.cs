using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of a query or of a modification of a GraphQL API as the last pass kept it (FR-104, FR-105): how it chooses its answer, the examples Microcks
/// holds, and how many Foundry left out. Without any, it has nothing to answer.
/// </summary>
public sealed record GraphQlMockViewModel(GraphQlDispatch Dispatch, IReadOnlyList<GraphQlExampleViewModel> Examples, int LeftOut)
{
    /// <summary>None when the last pass kept no mock of this operation.</summary>
    internal static GraphQlMockViewModel? Of(CatalogueEntry entry, string operation, CatalogueGraphQl? kept, Uri? mocks)
    {
        if (kept?.Mocks?.FirstOrDefault(mock => mock.Operation == operation) is not { } held)
        {
            return null;
        }

        var (api, name) = (entry.Api.Identity, new OperationKey(GraphQlOperation.NameIn(operation)));
        ExampleOfOperation Named(CatalogueGraphQlExample example) => new(new OperationKey(operation), example.Name);
        var (address, console) = mocks is null ? (null, null) : (MockAddress.OfGraphQl(mocks, api), MicrocksPage.Of(mocks, api, name));
        return new(
            held.ToDispatch(),
            [.. held.Examples.Select(example => GraphQlExampleViewModel.Of(example, address) with
            {
                Reviewed = entry.Examples.HasReviewed(Named(example)),
                ReadableByAgents = entry.Examples.AreReadableByAgents(Named(example), otherwise: false),
                MicrocksUrl = console?.Showing(example.Name).Value,
            })],
            held.LeftOut);
    }

    /// <summary>Whether the mock holds an example to answer with, shown or left out.</summary>
    internal bool Answers() => Examples.Count + LeftOut > 0;
}

/// <summary>
/// An example of an operation of a GraphQL API: its name, the query and the variables of its call, none when it has none, its response as Microcks
/// holds it, of which the mock gives the fields a call asks for alone, what the mock answers to this very call, and the name of the example it gives
/// instead, none unless it is another.
/// </summary>
public sealed record GraphQlExampleViewModel(string Name, string Query, string? Variables, string Response, GraphQlAnswered Answered, string? Given)
{
    /// <summary>Its call as a command; none when Foundry knows no address of Microcks, or when the mock does not answer it with this example.</summary>
    public string? Curl { get; init; }

    /// <summary>Whether a person reviewed it in Foundry before it was delivered.</summary>
    public bool Reviewed { get; init; }

    /// <summary>Its address in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>
    /// Whether an agent may read its call and its response (NFR-02): as the domain decides it for an example delivered through Foundry; never for any
    /// other, whose origin Foundry does not know, since a schema gives no example. The Markdown follows it; the page, read by a person, does not carry it.
    /// </summary>
    [JsonIgnore]
    public bool ReadableByAgents { get; init; }

    internal static GraphQlExampleViewModel Of(CatalogueGraphQlExample example, MockAddress? mock)
    {
        var call = example.ToCall();
        return new(example.Name, example.Query, example.Variables, example.Response, call.Answered, example.Given) { Curl = mock is null ? null : call.CurlTo(mock) };
    }
}
