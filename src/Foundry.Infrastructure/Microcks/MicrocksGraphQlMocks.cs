using Foundry.Application.Design.Published;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The examples of a GraphQL API in <c>GET /api/services/{name}:{version}?messages=true</c>, and what the mock of Microcks 1.16.0 answers to the call
/// of each. The map of the messages names an operation without its verb: a query and a mutation of one name share a list there, told apart by the
/// call. An operation whose arguments are all simple values is served by <c>QUERY_ARGS</c>, the values of the arguments its call passes compared with
/// those of the variables the example was imported with; one without a dispatcher always gives its first example; any other dispatcher was set by a
/// person. The mock gives the fields the call asks for alone, and its status is always 200. An example without a name is left out.
/// </summary>
internal static class MicrocksGraphQlMocks
{
    private const string ByArguments = "QUERY_ARGS";

    internal static IReadOnlyList<GraphQlOperationMock> Of(JsonTree held)
    {
        List<Operation> operations = [.. held.Path("service").Path("operations").Elements().Select(Read).Where(operation => operation is { Verb.Length: > 0, Name.Length: > 0 })];
        return [.. operations.Select(operation => Mock(operation, operations, held.Path("messagesMap").Path(operation.Name)))];
    }

    private static Operation Read(JsonTree operation) => new(
        operation.Path("method").AsText(string.Empty), operation.Path("name").AsText(string.Empty),
        operation.Path("dispatcher").AsText(string.Empty), operation.Path("dispatcherRules").AsText(string.Empty));

    private static GraphQlOperationMock Mock(Operation operation, List<Operation> operations, JsonTree messages)
    {
        List<Example> all = [.. messages.Elements().Select(pair => new Example(pair)).Where(example => example.Name.Length > 0)];
        return new GraphQlOperationMock(operation.Verb + " " + operation.Name, operation.Choice(),
            [.. all.Where(example => !example.IsOfAnother(operation, operations)).Select(example => Published(example, operation, all))]);
    }

    private static GraphQlMockExample Published(Example example, Operation operation, List<Example> all)
    {
        var (answer, given) = Answer(example, operation, all);
        return new GraphQlMockExample(example.Name, example.Request.Query, example.Response, answer)
        {
            Variables = example.Request.Variables,
            OperationName = example.Request.OperationName,
            Given = given,
        };
    }

    private static (GraphQlMockAnswer Answer, string? Given) Answer(Example example, Operation operation, List<Example> all)
    {
        if (example.Request.Call is not { } call || !call.Asks(operation.Verb, operation.Name))
        {
            return (GraphQlMockAnswer.Nothing, null);
        }

        if (operation.Choice() == GraphQlMockChoice.Rule || !call.IsAlone)
        {
            return (GraphQlMockAnswer.Untold, null);
        }

        var given = operation.Choice() == GraphQlMockChoice.First
            ? all.FirstOrDefault(other => other.Criteria is null) ?? all[0]
            : all.FirstOrDefault(other => other.Criteria == call.CriteriaOf(operation.Rules));
        if (given is null || !given.AnswersFor(operation.Name))
        {
            return (GraphQlMockAnswer.Nothing, null);
        }

        return ReferenceEquals(given, example) ? (GraphQlMockAnswer.Itself, null) : (GraphQlMockAnswer.Another, given.Name);
    }

    private sealed record Operation(string Verb, string Name, string Dispatcher, string Rules)
    {
        internal GraphQlMockChoice Choice() => Dispatcher switch
        {
            "" => GraphQlMockChoice.First,
            ByArguments => GraphQlMockChoice.Arguments,
            _ => GraphQlMockChoice.Rule,
        };
    }

    /// <summary>A named pair of a request and its response.</summary>
    private sealed class Example(JsonTree pair)
    {
        internal string Name { get; } = pair.Path("name").AsText(pair.Path("request").Path("name").AsText(string.Empty));

        internal MicrocksGraphQlRequest Request { get; } = MicrocksGraphQlRequest.Of(pair.Path("request").Path("content").AsText(string.Empty));

        internal string Response { get; } = pair.Path("response").Path("content").AsText(string.Empty);

        /// <summary>What Microcks finds the example by; none when its operation had no dispatcher as it was imported.</summary>
        internal string? Criteria { get; } = pair.Path("response").Path("dispatchCriteria") is { IsTextual: true } criteria ? criteria.AsText() : null;

        /// <summary>Whether its call is one of the operation of the same name and of the other verb.</summary>
        internal bool IsOfAnother(Operation operation, List<Operation> operations) =>
            Request.Call is { } call && !call.Asks(operation.Verb, operation.Name) && operations.Exists(other => other.Name == operation.Name && call.Asks(other.Verb, other.Name));

        /// <summary>
        /// Whether the mock can give this response: it takes the value of the operation under <c>data</c>, and the errors. A template Microcks fills
        /// (<c>{{ … }}</c>) may be no JSON until then.
        /// </summary>
        internal bool AnswersFor(string operation)
        {
            if (MicrocksGraphQlRequest.Json(Response) is not { } json)
            {
                return Response.Contains("{{", StringComparison.Ordinal);
            }

            return json.Path("errors") is { IsArray: true, IsEmpty: false } || !json.Path("data").Path(operation).IsMissing;
        }
    }
}
