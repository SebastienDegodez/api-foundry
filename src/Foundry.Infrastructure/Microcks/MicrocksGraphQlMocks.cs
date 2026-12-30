using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design.Published;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The examples of a GraphQL API in <c>GET /api/services/{name}:{version}?messages=true</c>, and what the mock of Microcks 1.16.0 answers to the call
/// of each. The map of the messages names an operation without its verb: a query and a mutation of one name share a list there, told apart by the
/// call. An operation whose arguments are all simple values is served by <c>QUERY_ARGS</c>, the values of the arguments its call passes compared with
/// those of the variables the example was imported with; one without a dispatcher always gives its first example; any other dispatcher was set by a
/// person. The mock gives the fields the call asks for alone, with the status 200 whatever the one of the example, save 400, which it takes for no
/// response at all. It refuses a call without a parameter the operation requires, which no example tells. An example without a name is left out, and
/// those beyond the first fifty of an operation are counted, not read.
/// </summary>
internal static class MicrocksGraphQlMocks
{
    private const int MostOfAnOperation = 50;

    internal static IReadOnlyList<GraphQlOperationMock> Of(JsonTree held)
    {
        List<MicrocksGraphQlOperation> operations = [.. held.Path("service").Path("operations").Elements()
            .Select(operation => new MicrocksGraphQlOperation(operation)).Where(operation => operation is { Verb.Length: > 0, Name.Length: > 0 })];
        var named = operations.ToLookup(operation => operation.Name);
        return [.. operations.Select(operation => Mock(
            operation, [.. named[operation.Name].Where(other => other.Verb != operation.Verb)], held.Path("messagesMap").Path(operation.Name)))];
    }

    private static GraphQlOperationMock Mock(MicrocksGraphQlOperation operation, List<MicrocksGraphQlOperation> others, JsonTree messages)
    {
        List<MicrocksGraphQlExample> all = [.. messages.Elements().Select(pair => new MicrocksGraphQlExample(pair, operation.Name)).Where(example => example.Name.Length > 0)];
        List<MicrocksGraphQlExample> own = others.Count == 0 ? all : [.. all.Where(example => !example.IsOfAnother(operation, others))];
        var given = new MicrocksGraphQlAnswers(operation, all);
        return new GraphQlOperationMock(operation.Verb + " " + operation.Name, operation.Choice, [.. own.Take(MostOfAnOperation).Select(given.Published)])
        {
            LeftOut = Math.Max(0, own.Count - MostOfAnOperation),
        };
    }
}

/// <summary>What the mock of an operation answers to the call of each of its examples, chosen among all that Microcks files under its name.</summary>
internal sealed class MicrocksGraphQlAnswers(MicrocksGraphQlOperation operation, IReadOnlyList<MicrocksGraphQlExample> all)
{
    /// <summary>The one an operation without dispatcher always gives.</summary>
    private readonly MicrocksGraphQlExample? first = all.FirstOrDefault(example => example.Criteria is null) ?? (all.Count > 0 ? all[0] : null);

    /// <summary>The first of each criteria.</summary>
    private readonly Dictionary<string, MicrocksGraphQlExample> found = all.Where(example => example.Criteria is not null)
        .DistinctBy(example => example.Criteria).ToDictionary(example => example.Criteria!, StringComparer.Ordinal);

    internal GraphQlMockExample Published(MicrocksGraphQlExample example)
    {
        var (answer, given) = Answer(example);
        return new GraphQlMockExample(example.Name, example.Request.Query, example.Response, answer)
        {
            Variables = example.Request.Variables,
            OperationName = example.Request.OperationName,
            Given = given,
        };
    }

    private (GraphQlMockAnswer Answer, string? Given) Answer(MicrocksGraphQlExample example)
    {
        if (operation.RequiresMore || example.Request.Call is not { } call || !call.Asks(operation.Verb, operation.Name))
        {
            return (GraphQlMockAnswer.Nothing, null);
        }

        if (operation.Choice == GraphQlMockChoice.Rule || operation.Arguments is not { } arguments || !call.IsAlone)
        {
            return (GraphQlMockAnswer.Untold, null);
        }

        var given = operation.Choice == GraphQlMockChoice.First ? first : found.GetValueOrDefault(call.CriteriaOf(arguments));
        if (given is not { IsGiven: true })
        {
            return (GraphQlMockAnswer.Nothing, null);
        }

        return ReferenceEquals(given, example) ? (GraphQlMockAnswer.Itself, null) : (GraphQlMockAnswer.Another, given.Name);
    }
}

/// <summary>A query or a mutation as Microcks serves it.</summary>
internal sealed partial class MicrocksGraphQlOperation(JsonTree operation)
{
    private const string ByArguments = "QUERY_ARGS";

    internal string Verb { get; } = operation.Path("method").AsText(string.Empty);

    internal string Name { get; } = operation.Path("name").AsText(string.Empty);

    internal GraphQlMockChoice Choice { get; } = operation.Path("dispatcher").AsText(string.Empty) switch
    {
        "" => GraphQlMockChoice.First,
        ByArguments => GraphQlMockChoice.Arguments,
        _ => GraphQlMockChoice.Rule,
    };

    /// <summary>
    /// The arguments its rules name as Microcks writes them (<c>id &amp;&amp; lang</c>), none without dispatcher; null for any other writing, which Microcks
    /// reads in its own way.
    /// </summary>
    internal IReadOnlySet<string>? Arguments { get; } = ArgumentsOf(operation);

    /// <summary>Whether it requires a parameter beside the call (a header, a cookie): the mock refuses a call without it.</summary>
    internal bool RequiresMore { get; } = operation.Path("parameterConstraints").Elements().Any(constraint => constraint.Path("required").AsBoolean(false));

    private static HashSet<string>? ArgumentsOf(JsonTree operation)
    {
        if (operation.Path("dispatcher").AsText(string.Empty) != ByArguments)
        {
            return [];
        }

        var named = operation.Path("dispatcherRules").AsText(string.Empty).Split("&&", StringSplitOptions.TrimEntries);
        return Array.TrueForAll(named, Named().IsMatch) ? named.ToHashSet(StringComparer.Ordinal) : null;
    }

    [GeneratedRegex(@"^[_A-Za-z][_0-9A-Za-z]*\z")]
    private static partial Regex Named();
}

/// <summary>A named pair of a request and its response, held for the operation of this name; its request and its response are read once, when they are asked for.</summary>
internal sealed class MicrocksGraphQlExample(JsonTree pair, string operation)
{
    private const int Refused = 400;

    private readonly Lazy<MicrocksGraphQlRequest> request = new(() => MicrocksGraphQlRequest.Of(pair.Path("request").Path("content").AsText(string.Empty)));
    private readonly Lazy<bool> given = new(() => IsServed(pair.Path("response").Path("status").AsText(string.Empty)) && HoldsAnAnswer(pair.Path("response").Path("content").AsText(string.Empty), operation));

    internal string Name { get; } = pair.Path("name").AsText(pair.Path("request").Path("name").AsText(string.Empty));

    internal MicrocksGraphQlRequest Request => request.Value;

    internal string Response { get; } = pair.Path("response").Path("content").AsText(string.Empty);

    /// <summary>What Microcks finds the example by; none when its operation had no dispatcher as it was imported.</summary>
    internal string? Criteria { get; } = pair.Path("response").Path("dispatchCriteria") is { IsTextual: true } criteria ? criteria.AsText() : null;

    /// <summary>Whether the mock can give its response.</summary>
    internal bool IsGiven => given.Value;

    /// <summary>Whether its call is one of another operation of the same name.</summary>
    internal bool IsOfAnother(MicrocksGraphQlOperation own, List<MicrocksGraphQlOperation> others) =>
        Request.Call is { } call && !call.Asks(own.Verb, own.Name) && others.Exists(other => call.Asks(other.Verb, other.Name));

    /// <summary>Whether the mock answers for a response of this status: it takes 400 for no response, and fails on what is no status.</summary>
    private static bool IsServed(string status) =>
        status.Length == 0 || (int.TryParse(status, NumberStyles.None, CultureInfo.InvariantCulture, out var code) && code is >= 100 and < 600 and not Refused);

    /// <summary>
    /// Whether this content is an answer the mock can give: it takes the value of the operation under <c>data</c>, and the errors; a <c>data</c> that is
    /// null is given as it is. A template Microcks fills (<c>{{ … }}</c>) may be no JSON until then.
    /// </summary>
    private static bool HoldsAnAnswer(string content, string operation)
    {
        if (MicrocksGraphQlRequest.Json(content) is not { } json)
        {
            return content.Contains("{{", StringComparison.Ordinal);
        }

        var data = json.Path("data");
        return data.IsNull || !data.Path(operation).IsMissing || json.Path("errors") is { IsArray: true, IsEmpty: false };
    }
}
