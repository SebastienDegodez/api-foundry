using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Reads an existing Arazzo document as a bounded YAML tree (Anti-Corruption Layer, E3.8; JSON is YAML): no YAML or JSON
/// type leaves it. The document is untrusted (§11 Données): at most <see cref="Largest"/> characters,
/// <see cref="Deepest"/> levels deep, a mapping, passing the <c>arazzo-1.1</c> check (<see cref="ArazzoSchemaCheck"/>, the
/// one of the deliveries); otherwise <see cref="ArazzoNotReadableException"/> with its first <see cref="MostFindings"/>
/// findings. Nothing it references is fetched: the <c>url</c> of its source descriptions, a <c>$ref</c> and a parameter
/// given by <c>reference</c> are not read. Of each step: its <c>stepId</c>, its <c>operationId</c> or <c>operationPath</c>,
/// at most <see cref="MostEntries"/> parameters (name and value, a number or a boolean read as its text), outputs and
/// success criteria, a text over <see cref="Longest"/> characters not read; of every source description, the name and the
/// <c>url</c> as written.
/// </summary>
public sealed class YamlArazzoReader : IArazzoReaderGateway
{
    internal const int Largest = 1_048_576;
    internal const int Deepest = 32;
    internal const int MostFindings = 5;
    internal const int MostEntries = 20;
    internal const int Longest = 300;
    private const int LongestFinding = 200;
    private const string CheckedAs = "document.arazzo.yaml";

    /// <summary>
    /// The nodes an Arazzo document may expand to, aliases included: far above a real workflow file, far below what an
    /// alias bomb of a few hundred bytes would allocate. Read first, so the schema check only ever sees a bounded document.
    /// </summary>
    private const int ExpandedNodes = 50_000;

    public WrittenWorkflows Read(ArazzoDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Content.Length > Largest)
        {
            throw Refused(document, ["larger than 1 MiB"]);
        }

        var root = Tree(document);
        var findings = ArazzoSchemaCheck.Check(new ProposedFiles([new ProposedFile(CheckedAs, document.Content)]))
            .Findings.Select(finding => finding.Detail()).ToList();
        if (findings.Count > 0)
        {
            throw Refused(document, findings);
        }

        return new WrittenWorkflows([.. Elements(root["workflows"]).Select(Workflow)], Sources(root["sourceDescriptions"]));
    }

    private static JsonObject Tree(ArazzoDocument document)
    {
        var read = YamlDocument.Read(document.Content, ExpandedNodes);
        if (read.Unreadable is not null || Depth(read.Tree) > Deepest)
        {
            throw Refused(document, ["not YAML or JSON, or deeper than " + Deepest + " levels"]);
        }

        return read.Tree as JsonObject ?? throw Refused(document, ["not a mapping"]);
    }

    /// <summary>The source descriptions, name and <c>url</c> as written, never fetched.</summary>
    private static ValueList<WrittenSource> Sources(JsonNode? sources) =>
    [
        .. Elements(sources).Select(source => Text(source["name"]) is { } name ? new WrittenSource(name, Text(source["url"]) ?? string.Empty) : null)
            .OfType<WrittenSource>(),
    ];

    private static WrittenWorkflow Workflow(JsonNode workflow) =>
        new(Text(workflow["workflowId"]) ?? string.Empty, [.. Elements(workflow["steps"]).Select(Step)]);

    private static WrittenStep Step(JsonNode step)
    {
        var parameters = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in Elements(step["parameters"]).Take(MostEntries))
        {
            if (Text(parameter["name"]) is { } name && Scalar(parameter["value"]) is { } value)
            {
                parameters[name] = value;
            }
        }

        var outputs = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var output in (step["outputs"] as JsonObject ?? []).Take(MostEntries))
        {
            if (Text(output.Value) is { } value)
            {
                outputs[output.Key] = value;
            }
        }

        var criteria = Elements(step["successCriteria"]).Take(MostEntries).Select(criterion => Text(criterion["condition"])).OfType<string>();
        return new WrittenStep(
            Text(step["stepId"]) ?? string.Empty,
            new WrittenCall(
                new WrittenOperation(Text(step["operationId"]), Text(step["operationPath"])),
                new WrittenExchange(parameters, new WrittenResults(outputs, criteria))));
    }

    /// <summary>A text, a number or a boolean, as text of at most <see cref="Longest"/> characters.</summary>
    private static string? Scalar(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
            ? value.ToJsonString()
            : Text(node);

    /// <summary>A text of at most <see cref="Longest"/> characters; none otherwise.</summary>
    private static string? Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) && text.Length <= Longest ? text : null;

    private static IEnumerable<JsonNode> Elements(JsonNode? sequence) =>
        sequence is JsonArray items ? items.OfType<JsonNode>() : [];

    /// <summary>How many mappings and sequences nest in the tree, the root counted.</summary>
    private static int Depth(JsonNode? node) => node switch
    {
        JsonObject mapping => 1 + mapping.Select(member => Depth(member.Value)).DefaultIfEmpty(0).Max(),
        JsonArray sequence => 1 + sequence.Select(Depth).DefaultIfEmpty(0).Max(),
        _ => 0,
    };

    private static ArazzoNotReadableException Refused(ArazzoDocument document, IEnumerable<string> findings) =>
        new(document.Name, [.. findings.Take(MostFindings).Select(finding => finding[..Math.Min(LongestFinding, finding.Length)])]);

    /// <summary>The async twin of <see cref="Read"/>: the same workflows, read in memory.</summary>
    public ValueTask<WrittenWorkflows> ReadAsync(ArazzoDocument document, CancellationToken cancellationToken) => ValueTask.FromResult(Read(document));
}
