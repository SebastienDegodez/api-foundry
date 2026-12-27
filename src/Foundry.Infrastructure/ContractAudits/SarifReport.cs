using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Domain.Contract;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Writes the findings of one contract audit as a SARIF 2.1.0 log (E1.19), the format code review tools read: one run of
/// the tool <see cref="Tool"/>, one <c>result</c> per finding (its rule, level, message, one physical location per place,
/// the contract's artifact and line, and the operation or component as logical location), one
/// <c>reportingDescriptor</c> per rule cited with its version, family and explanation. A contract without defect gives a
/// run without result. The same audit gives the same bytes. The log is written as it goes, without
/// reflection (Native AOT): a contract with very many findings never has its whole report in memory.
/// </summary>
internal sealed class SarifReport(IRuleWording wording)
{
    internal const string Tool = "API Foundry";
    private const string Schema = "https://json.schemastore.org/sarif-2.1.0.json";
    private const string Information = "https://github.com/SebastienDegodez/api-foundry";
    private const string FileScheme = "file:";

    /// <summary>What the writer may hold before it hands it to the destination.</summary>
    private const int HeldBytes = 64 * 1024;

    /// <summary>Non-ASCII text is kept as it is.</summary>
    private static readonly JsonWriterOptions Indented = new() { Indented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Writes the SARIF log of this audit in UTF-8, without a byte order mark.</summary>
    public async Task WriteAsync(ContractAudit audit, Stream destination, CancellationToken cancellationToken)
    {
        await using (var writer = new Utf8JsonWriter(destination, Indented))
        {
            writer.WriteStartObject();
            writer.WriteString("$schema", Schema);
            writer.WriteString("version", "2.1.0");
            writer.WriteStartArray("runs");
            await RunAsync(writer, audit, cancellationToken);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        await destination.WriteAsync("\n"u8.ToArray(), cancellationToken);
    }

    private async Task RunAsync(Utf8JsonWriter writer, ContractAudit audit, CancellationToken cancellationToken)
    {
        var rules = audit.Report.Findings.Citations();
        var artifact = Artifact(audit.Contract.Origin.Artifact);
        writer.WriteStartObject();
        writer.WriteStartObject("tool");
        Driver(writer, audit.Report.Ruleset, rules);
        writer.WriteEndObject();
        writer.WriteStartArray("results");
        foreach (var finding in audit.Report.Findings.Values)
        {
            writer.WriteStartObject();
            Result(writer, finding, RuleIndex(rules, finding));
            await LocationsAsync(writer, finding, artifact, cancellationToken);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private void Driver(Utf8JsonWriter writer, AuditedRuleset ruleset, IReadOnlyList<RuleCitation> rules)
    {
        writer.WriteStartObject("driver");
        writer.WriteString("name", Tool);
        writer.WriteString("informationUri", Information);
        writer.WriteStartObject("properties");
        writer.WriteString("ruleset", ruleset.Text());
        writer.WriteStartArray("disabledRules");
        foreach (var rule in ruleset.Disabled.Values)
        {
            writer.WriteStringValue(rule.Text());
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.WriteStartArray("rules");
        foreach (var rule in rules)
        {
            Descriptor(writer, rule);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private void Descriptor(Utf8JsonWriter writer, RuleCitation rule)
    {
        var identity = rule.Rule.Identity;
        writer.WriteStartObject();
        writer.WriteString("id", identity.Id);
        writer.WriteString("name", identity.Text());
        Text(writer, "shortDescription", wording.Title(identity));
        Text(writer, "fullDescription", wording.Explanation(identity));
        writer.WriteStartObject("defaultConfiguration");
        writer.WriteString("level", rule.Level.Identifier);
        writer.WriteEndObject();
        writer.WriteStartObject("properties");
        writer.WriteNumber("version", identity.Version);
        writer.WriteString("family", rule.Rule.Family.Identifier);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static int RuleIndex(IReadOnlyList<RuleCitation> rules, Finding finding) =>
        rules.Select((rule, index) => (rule, index)).First(candidate => candidate.rule == finding.Citation).index;

    private void Result(Utf8JsonWriter writer, Finding finding, int ruleIndex)
    {
        var rule = finding.Citation.Rule;
        var arguments = finding.Observation.Arguments.Values;
        writer.WriteString("ruleId", rule.Identity.Id);
        writer.WriteNumber("ruleIndex", ruleIndex);
        writer.WriteString("level", finding.Citation.Level.Identifier);
        Text(writer, "message", wording.Message(rule.Identity, arguments) + ". " + wording.Explanation(rule.Identity) + " (" + rule.Identity.Text() + ")");
        if (rule.Family == RuleFamily.Security)
        {
            writer.WriteStartObject("properties");
            writer.WriteString("owaspCategory", arguments[0]);
            writer.WriteEndObject();
        }
    }

    /// <summary>One finding may name every place of a large contract: what is written leaves the memory place after place.</summary>
    private static async Task LocationsAsync(Utf8JsonWriter writer, Finding finding, string artifact, CancellationToken cancellationToken)
    {
        writer.WriteStartArray("locations");
        foreach (var location in finding.Observation.Locations.Values)
        {
            Place(writer, location, artifact);
            if (writer.BytesPending > HeldBytes)
            {
                await writer.FlushAsync(cancellationToken);
            }
        }
        writer.WriteEndArray();
    }

    private static void Place(Utf8JsonWriter writer, Location location, string artifact)
    {
        writer.WriteStartObject();
        writer.WriteStartObject("physicalLocation");
        writer.WriteStartObject("artifactLocation");
        writer.WriteString("uri", artifact);
        writer.WriteEndObject();
        writer.WriteStartObject("region");
        writer.WriteNumber("startLine", location.Line.Number);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteStartArray("logicalLocations");
        writer.WriteStartObject();
        writer.WriteString("fullyQualifiedName", location.Site.Name);
        writer.WriteString("kind", location.Site.Kind == SiteKind.Operation ? "function" : "type");
        writer.WriteEndObject();
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void Text(Utf8JsonWriter writer, string property, string text)
    {
        writer.WriteStartObject(property);
        writer.WriteString("text", text);
        writer.WriteEndObject();
    }

    /// <summary>
    /// The artifact as a relative URI reference (<c>Order%20API-1.3.yaml</c>), or as the <c>file:</c> URI it already is.
    /// </summary>
    private static string Artifact(string path) =>
        path.StartsWith(FileScheme, StringComparison.Ordinal) ? path : string.Concat(System.Text.Encoding.UTF8.GetBytes(path).Select(Escaped));

    private static string Escaped(byte value) =>
        value is >= 0x20 and < 0x7F && !" \"%<>\\^`{|}#?[]".Contains((char)value, StringComparison.Ordinal)
            ? ((char)value).ToString()
            : "%" + value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture);
}
