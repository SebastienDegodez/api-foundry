using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.GraphQl;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The examples of a GraphQL API in the APIExamples files, as the mock answers them. One the mock of Microcks would not give as it is
/// written fails, whoever wrote it, for the reason it would: it evaluates each expression of an answer (<see cref="GraphQlAnswering"/>), refuses a query that names
/// a variable without value, and gives the first of two examples with the same arguments, which is named. The variables and the answer are then held against
/// the types of the schema, as <see cref="BodyConformance"/> does for a call of REST (<see cref="TranslatedGraphQl"/>).
/// </summary>
internal static partial class GraphQlBodies
{
    private const string Response = "response";
    private const string Variables = "request.variables";

    internal static CheckResult Check(TranslatedGraphQl schema, OpenApiDocument? document, IReadOnlyList<ApiExamplesFile> files)
    {
        var schemas = document is null ? null : new ContractSchemas(document, together: true);
        var met = new Dictionary<(string Operation, string Arguments), string>();
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files.SelectMany(file => BodyConformance.Examples(file.Tree)).SelectMany(example =>
        {
            var path = GraphQlFileKeys.Of(example.Operation, example.Exchange).Value + " " + example.Name;
            return new[]
            {
                Finding(FindingReason.NotAnsweredAsWritten, path, Evaluated(example.Exchange)),
                Unanswered(path, example.Operation, example.Name, example.Exchange, met),
                Finding(FindingReason.BodyOffContract, path, Refused(example.Operation, example.Exchange)),
            };
        }).OfType<CheckFinding>()]);

        IEnumerable<string> Refused(string operation, JsonObject exchange) =>
            schemas is not null && schema.RequestOf(GraphQlFileKeys.Of(operation, exchange)) is { } request
                ? Told(schema, operation, exchange, [.. BodyConformance.Refused(document!, schemas, request, Answering(exchange, operation))])
                : [];
    }

    /// <summary>
    /// The exchange as the schema describes it: errors every client can read are left aside, and with them an answer whose place they took.
    /// </summary>
    private static JsonObject Answering(JsonObject exchange, string operation)
    {
        if ((exchange[Response] as JsonObject)?["body"] is not JsonObject body || body["errors"] is not JsonArray { Count: > 0 } errors || !errors.All(IsReadable))
        {
            return exchange;
        }

        var answering = (JsonObject)exchange.DeepClone();
        var answer = (JsonObject)answering[Response]!;
        ((JsonObject)answer["body"]!).Remove("errors");
        if (body["data"] is null || body["data"] is JsonObject { Count: 1 } data && data.ContainsKey(operation) && data[operation] is null)
        {
            answer.Remove("body");
        }

        return answering;
    }

    private static bool IsReadable(JsonNode? error) => (error as JsonObject)?["message"] is JsonValue message && message.GetValueKind() == JsonValueKind.String;

    /// <summary>What is refused of an example, but a field its answer lacks because its query does not ask for it: the mock gives what is written, and nobody waits for more.</summary>
    private static IEnumerable<string> Told(TranslatedGraphQl schema, string operation, JsonObject exchange, IReadOnlyList<RefusedField> refused)
    {
        var owed = refused.Any(field => field.IsLacking) ? Owed(schema, operation, exchange) : null;
        return refused.Where(field => !field.IsLacking || owed is null || owed.Contains(Rank().Replace(field.Place, string.Empty))).Select(field => field.Place);
    }

    /// <summary>The fields the query of an example asks for and its answer lacks; none when the query cannot be read, or does not fit the answer.</summary>
    private static HashSet<string>? Owed(TranslatedGraphQl schema, string operation, JsonObject exchange) =>
        GraphQlFileKeys.Sent(exchange) is { } body && SentGraphQl.OfBody(body.ToJsonString()) is { } sent && GraphQlQueries.Asked(sent) is { } asked
        && exchange[Response]?["body"]?["data"]?[operation] is { } answer && GraphQlAnswering.Lacking(asked, schema.AnswerTypes(), operation, new ExampleValue(answer.ToJsonString())) is { } lacking
            ? [.. lacking.Select(field => "data." + operation + "." + field)]
            : null;

    /// <summary>What Microcks would evaluate instead of giving it, but the expressions Foundry writes for the fields that change at every call.</summary>
    private static string[] Evaluated(JsonObject exchange) =>
        ((exchange[Response] as JsonObject)?["body"]) switch
        {
            JsonObject body => body.Any(member => member.Key == "data" ? IsEvaluated(member.Value) : IsTemplate(member.Key) || member.Value is { } value && IsTemplate(value.ToJsonString())),
            { } answer => IsTemplate(answer.ToJsonString()),
            null => false,
        } ? [Response] : [];

    private static bool IsEvaluated(JsonNode? value) => value switch
    {
        JsonObject members => members.Any(member => IsTemplate(member.Key) || IsEvaluated(member.Value)),
        JsonArray elements => elements.Any(IsEvaluated),
        JsonValue text when text.TryGetValue<string>(out var written) => IsTemplate(written) && !GraphQlAnswering.IsWritten(written),
        _ => false,
    };

    private static bool IsTemplate(string text) => GraphQlAnswering.IsEvaluated(text);

    /// <summary>Why the call of an example does not get its answer: a variable without value, else an earlier example with the same arguments.</summary>
    private static CheckFinding? Unanswered(string path, string operation, string name, JsonObject exchange, Dictionary<(string Operation, string Arguments), string> met)
    {
        var variables = GraphQlFileKeys.Sent(exchange)?["variables"] as JsonObject;
        var valued = (variables ?? []).Where(variable => variable.Value is not null).Select(variable => variable.Key).ToHashSet(StringComparer.Ordinal);
        var empty = Variable().Matches(GraphQlFileKeys.QueryOf(exchange) ?? string.Empty)
            .Where(variable => !IsLeftToComplete(variable, variables)).Select(variable => variable.Groups[1].Value).Where(named => !valued.Contains(named)).ToList();
        if (empty.Count > 0 || valued.Count == 0)
        {
            return Finding(FindingReason.VariableWithoutValue, path, empty.Distinct().Select(named => Variables + "." + named));
        }

        var arguments = (operation, GraphQlAnswering.Compared(variables!.ToJsonString()));
        return met.TryAdd(arguments, name) ? null : new CheckFinding(FindingReason.SameArgumentsAsBefore, path, met[arguments]);
    }

    /// <summary>Whether a variable the query requires is not given yet: the contract tells it is to complete.</summary>
    private static bool IsLeftToComplete(Match variable, JsonObject? variables) =>
        variable.Groups[2].Value.EndsWith('!') && variables?.ContainsKey(variable.Groups[1].Value) is not true;

    internal static CheckFinding? Finding(FindingReason reason, string path, IEnumerable<string> places) =>
        string.Join(", ", places) is { Length: > 0 } told ? new CheckFinding(reason, path, told) : null;

    /// <summary>The rank of an element in a place: <c>[0]</c>.</summary>
    [GeneratedRegex(@"\[\d+\]", RegexOptions.CultureInvariant)]
    private static partial Regex Rank();

    /// <summary>A variable a query declares, and its type: <c>$id: ID!</c>.</summary>
    [GeneratedRegex(@"\$([_A-Za-z][_0-9A-Za-z]*)\s*:\s*([\[\]!_0-9A-Za-z]*)", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}
