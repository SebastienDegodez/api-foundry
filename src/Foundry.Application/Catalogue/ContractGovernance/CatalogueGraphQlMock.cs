using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of an operation of a GraphQL API as the catalogue keeps it beside the schema: the operation, as its page names it (<c>QUERY film</c>), how the mock
/// chooses its answer (<c>arguments</c>, <c>first</c>, <c>rule</c>), and the examples a page can show. The shape is the one stored: its property
/// names and their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueGraphQlMock(string Operation, string Dispatch, IReadOnlyList<CatalogueGraphQlExample> Examples)
{
    /// <summary>The ways to choose as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GraphQlDispatch> Dispatches = new Dictionary<string, GraphQlDispatch>(StringComparer.Ordinal)
    {
        ["arguments"] = GraphQlDispatch.Arguments,
        ["first"] = GraphQlDispatch.First,
        ["rule"] = GraphQlDispatch.Rule,
    };

    /// <summary>How many examples Foundry left out: Microcks holds more than a page can show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int LeftOut { get; init; }

    /// <summary>A way kept by a later version is a rule Foundry does not read.</summary>
    internal GraphQlDispatch ToDispatch() => Dispatches.GetValueOrDefault(Dispatch, GraphQlDispatch.Rule);
}

/// <summary>
/// An example of an operation of a GraphQL API: its name, the query of its call, its response as Microcks holds it, and what the mock answers to
/// this call (<c>itself</c>, <c>another</c>, <c>nothing</c>, <c>untold</c>).
/// </summary>
public sealed record CatalogueGraphQlExample(string Name, string Query, string Response, string Answered)
{
    /// <summary>The answers as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GraphQlAnswered> Answers = new Dictionary<string, GraphQlAnswered>(StringComparer.Ordinal)
    {
        ["itself"] = GraphQlAnswered.Itself,
        ["another"] = GraphQlAnswered.Another,
        ["nothing"] = GraphQlAnswered.Nothing,
        ["untold"] = GraphQlAnswered.Untold,
    };

    /// <summary>The variables of the call, as JSON; none when it has none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Variables { get; init; }

    /// <summary>The operation the call names among those its query writes; none unless it names one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OperationName { get; init; }

    /// <summary>The example the mock answers with instead; none unless it is another.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Given { get; init; }

    /// <summary>The call of the domain; an answer kept by a later version is one Foundry does not know.</summary>
    internal GraphQlExampleCall ToCall() =>
        new(new GraphQlRequest(Query, new GraphQlRequestInput(Variables, OperationName)), Answers.GetValueOrDefault(Answered, GraphQlAnswered.Untold));
}
