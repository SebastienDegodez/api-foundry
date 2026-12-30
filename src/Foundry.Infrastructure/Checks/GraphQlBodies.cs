using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.GraphQl;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The examples of a GraphQL API in the APIExamples files, as the mock answers them. One the mock of Microcks would not give as it is
/// written fails, whoever wrote it: it evaluates each expression of an answer (<see cref="GraphQlAnswering"/>), refuses a query that names
/// a variable without value, and gives the first of two examples with the same arguments. The variables and the answer are then held against
/// the types of the schema, as <see cref="BodyConformance"/> does for a call of REST (<see cref="TranslatedGraphQl"/>).
/// </summary>
internal static partial class GraphQlBodies
{
    private const string Response = "response";
    private const string Variables = "request.variables";

    internal static CheckResult Check(TranslatedGraphQl schema, OpenApiDocument? document, IReadOnlyList<ApiExamplesFile> files)
    {
        var schemas = document is null ? null : new ContractSchemas(document);
        var met = new HashSet<(string Operation, string Arguments)>();
        return new CheckResult(DeliveryCheck.BodiesConform, [.. files.SelectMany(file => BodyConformance.Examples(file.Tree)).SelectMany(example =>
        {
            var path = GraphQlFileKeys.Of(example.Operation, example.Exchange).Value + " " + example.Name;
            return new[]
            {
                Finding(FindingReason.NotAnsweredAsWritten, path, AnsweredOtherwise(example.Operation, example.Exchange, met)),
                Finding(FindingReason.BodyOffContract, path, Refused(example.Operation, example.Exchange)),
            };
        }).OfType<CheckFinding>()]);

        IEnumerable<string> Refused(string operation, JsonObject exchange) =>
            schemas is not null && schema.RequestOf(GraphQlFileKeys.Of(operation, exchange)) is { } request
                ? BodyConformance.Refused(document!, schemas, request, exchange)
                : [];
    }

    private static IEnumerable<string> AnsweredOtherwise(string operation, JsonObject exchange, HashSet<(string Operation, string Arguments)> met)
    {
        var variables = GraphQlFileKeys.Sent(exchange)?["variables"] as JsonObject;
        var valued = (variables ?? []).Where(variable => variable.Value is not null).Select(variable => variable.Key).ToHashSet(StringComparer.Ordinal);
        var named = Variable().Matches(GraphQlFileKeys.QueryOf(exchange) ?? string.Empty)
            .Where(variable => !IsLeftToComplete(variable, variables)).Select(variable => variable.Groups[1].Value);
        if (!named.All(valued.Contains) || (valued.Count > 0 && !met.Add((operation, GraphQlAnswering.Compared(variables!.ToJsonString())))))
        {
            yield return Variables;
        }

        if ((exchange[Response] as JsonObject)?["body"] is { } answer && GraphQlAnswering.IsEvaluated(answer.ToJsonString()))
        {
            yield return Response;
        }
    }

    /// <summary>Whether a variable the query requires is not given yet: the contract tells it is to complete.</summary>
    private static bool IsLeftToComplete(Match variable, JsonObject? variables) =>
        variable.Groups[2].Value.EndsWith('!') && variables?.ContainsKey(variable.Groups[1].Value) is not true;

    private static CheckFinding? Finding(FindingReason reason, string path, IEnumerable<string> places) =>
        string.Join(", ", places) is { Length: > 0 } told ? new CheckFinding(reason, path, told) : null;

    /// <summary>A variable a query declares, and its type: <c>$id: ID!</c>.</summary>
    [GeneratedRegex(@"\$([_A-Za-z][_0-9A-Za-z]*)\s*:\s*([\[\]!_0-9A-Za-z]*)", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}
