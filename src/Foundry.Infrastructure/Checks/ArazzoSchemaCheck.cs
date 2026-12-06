using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The Arazzo files (<c>*.arazzo.yaml</c>, <c>.yml</c> or <c>.json</c>, PRD §10) against the Arazzo JSON schema of the OpenAPI
/// Initiative (E3.3), then what the schema cannot say: each workflow id once, each step id once in its workflow, and each
/// <c>$steps.&lt;step&gt;.outputs.&lt;name&gt;</c> naming an output an earlier step of the workflow declares. Microcks does not
/// import Arazzo (§14 H8): this check is the only proof of a workflow's structure.
/// </summary>
internal static partial class ArazzoSchemaCheck
{
    private static readonly string[] Suffixes = [".arazzo.yaml", ".arazzo.yml", ".arazzo.json"];

    /// <summary>Whether the path names an Arazzo file.</summary>
    internal static bool IsArazzo(ProposedFile file) =>
        Suffixes.Any(suffix => file.Path.EndsWith(suffix, StringComparison.Ordinal));

    /// <summary>The Arazzo files of the delivery; passed when it holds none.</summary>
    internal static CheckResult Check(ProposedFiles delivered) =>
        new(DeliveryCheck.ArazzoValid, [.. delivered.Where(IsArazzo).SelectMany(Findings)]);

    private static IEnumerable<CheckFinding> Findings(ProposedFile file)
    {
        var document = YamlDocument.Read(file.Content);
        if (document.Unreadable is not null)
        {
            return [Violation(file, "/ : not YAML")];
        }

        if (document.Tree is not JsonObject root)
        {
            return [Violation(file, "/ : not a mapping")];
        }

        var schemaFindings = SchemaErrors.Explained(Schemas.Arazzo.Value, root)
            .Select(error => Violation(file, error.InstanceLocation + " : " + error.Message));
        return [.. schemaFindings, .. References(file, root)];
    }

    private static List<CheckFinding> References(ProposedFile file, JsonObject root)
    {
        var findings = new List<CheckFinding>();
        var workflowIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var workflow in Elements(root["workflows"]))
        {
            var workflowId = Text(workflow["workflowId"]);
            if (!workflowIds.Add(workflowId))
            {
                findings.Add(Violation(file, "/workflows : workflowId " + workflowId + " is not unique"));
            }

            findings.AddRange(StepFindings(file, workflow, workflowId));
        }

        return findings;
    }

    private static List<CheckFinding> StepFindings(ProposedFile file, JsonNode? workflow, string workflowId)
    {
        var findings = new List<CheckFinding>();
        var outputs = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var step in Elements(workflow?["steps"]))
        {
            var stepId = Text(step["stepId"]);
            findings.AddRange(StepOutputs(step)
                .Where(reference => !(outputs.TryGetValue(reference.Groups[1].Value, out var declared) && declared.Contains(reference.Groups[2].Value)))
                .Select(reference => Violation(file, "/workflows/" + workflowId + "/" + stepId + " : " + reference.Value + " names no output of an earlier step")));
            if (outputs.ContainsKey(stepId))
            {
                findings.Add(Violation(file, "/workflows/" + workflowId + " : stepId " + stepId + " is not unique"));
            }

            outputs.TryAdd(stepId, [.. (step["outputs"] as JsonObject)?.Select(output => output.Key) ?? []]);
        }

        return findings;
    }

    private static IEnumerable<Match> StepOutputs(JsonNode step) =>
        Elements(step["parameters"])
            .Select(parameter => parameter["value"])
            .OfType<JsonValue>()
            .Select(value => value.TryGetValue<string>(out var text) ? text : null)
            .OfType<string>()
            .SelectMany(text => StepOutput().Matches(text));

    private static IEnumerable<JsonNode> Elements(JsonNode? sequence) =>
        sequence is JsonArray items ? items.OfType<JsonNode>() : [];

    private static string Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToString() ?? string.Empty;

    private static CheckFinding Violation(ProposedFile file, string detail) =>
        new(FindingReason.SchemaViolation, file.Path, detail);

    [GeneratedRegex(@"\$steps\.([A-Za-z0-9_\-]+)\.outputs\.([A-Za-z0-9.\-_]+)")]
    private static partial Regex StepOutput();
}
