using System.Text.Json.Nodes;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.Checks;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Adapter of <see cref="IExampleStatuses"/> (FR-104): the status of the response of each example the APIExamples files of a
/// delivery give (<c>operations.&lt;operation&gt;.&lt;example&gt;.response.status</c>), read from their text only. A file it
/// cannot read, an example without a status, gives none; the first file that gives one to an example decides.
/// </summary>
internal sealed class ApiExamplesStatuses : IExampleStatuses
{
    public ExampleStatuses Of(ProposedFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var statuses = new Dictionary<ReviewItemKey, string>();
        foreach (var (key, status) in ApiExamplesFile.Of(files).SelectMany(file => StatusesOf(file.Tree)))
        {
            statuses.TryAdd(key, status);
        }

        return new ExampleStatuses(statuses);
    }

    private static IEnumerable<(ReviewItemKey Key, string Status)> StatusesOf(JsonObject? tree) =>
        Members(tree?["operations"]).SelectMany(operation => Members(operation.Value)
            .Select(example => (Key: new ReviewItemKey(GraphQlFileKeys.Of(operation.Key, example.Value), new ItemName(example.Key)), Status: StatusOf(example.Value)))
            .Where(found => found.Status is not null)
            .Select(found => (found.Key, found.Status!)));

    private static IEnumerable<KeyValuePair<string, JsonNode?>> Members(JsonNode? node) =>
        node as JsonObject ?? Enumerable.Empty<KeyValuePair<string, JsonNode?>>();

    private static string? StatusOf(JsonNode? example) =>
        ((example as JsonObject)?["response"] as JsonObject)?["status"] is JsonValue status && status.ToString().Trim() is { Length: > 0 } code ? code : null;
}
