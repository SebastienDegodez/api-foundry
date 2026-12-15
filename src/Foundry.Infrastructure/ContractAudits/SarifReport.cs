using Foundry.Application.ContractAudits;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Contract;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Writes the findings of one contract audit as a SARIF 2.1.0 log (E1.19), the format code review tools read: one run of
/// the tool <see cref="Tool"/>, one <c>result</c> per finding (its rule, level, message, one physical location per place,
/// the contract's artifact and line, and the operation or component as logical location), one
/// <c>reportingDescriptor</c> per rule cited with its version, family and explanation. A contract without defect gives a
/// run without result. The same audit gives the same bytes. The log is a <see cref="JsonNode"/> tree built by hand and
/// written without reflection (Native AOT).
/// </summary>
internal sealed class SarifReport(IRuleWording wording) : ISarifAuditReportGateway
{
    internal const string Tool = "API Foundry";
    private const string Schema = "https://json.schemastore.org/sarif-2.1.0.json";
    private const string Information = "https://github.com/SebastienDegodez/api-foundry";
    private const string FileScheme = "file:";

    /// <summary>The SARIF log of this audit, as text.</summary>
    public string Write(ContractAudit audit)
    {
        var rules = audit.Report.Findings.Citations();
        var artifact = Artifact(audit.Contract.Origin.Artifact);
        var run = new JsonObject
        {
            ["tool"] = new JsonObject { ["driver"] = Driver(audit, rules) },
            ["results"] = new JsonArray([.. audit.Report.Findings.Values.Select(finding => Result(finding, RuleIndex(rules, finding), artifact))]),
        };
        var log = new JsonObject { ["$schema"] = Schema, ["version"] = "2.1.0", ["runs"] = new JsonArray(run) };
        return Indented(log) + "\n";
    }

    /// <summary>The log indented, non-ASCII text kept as it is.</summary>
    private static string Indented(JsonNode log)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            log.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private JsonObject Driver(ContractAudit audit, IReadOnlyList<RuleCitation> rules) => new()
    {
        ["name"] = Tool,
        ["informationUri"] = Information,
        ["properties"] = new JsonObject
        {
            ["ruleset"] = audit.Report.Ruleset.Text(),
            ["disabledRules"] = new JsonArray([.. audit.Report.Ruleset.Disabled.Values.Select(rule => (JsonNode)rule.Text())]),
        },
        ["rules"] = new JsonArray([.. rules.Select(rule => (JsonNode)Descriptor(rule))]),
    };

    private JsonObject Descriptor(RuleCitation rule) => new()
    {
        ["id"] = rule.Rule.Identity.Id,
        ["name"] = rule.Rule.Identity.Text(),
        ["shortDescription"] = new JsonObject { ["text"] = wording.Title(rule.Rule.Identity) },
        ["fullDescription"] = new JsonObject { ["text"] = wording.Explanation(rule.Rule.Identity) },
        ["defaultConfiguration"] = new JsonObject { ["level"] = rule.Level.Identifier },
        ["properties"] = new JsonObject { ["version"] = rule.Rule.Identity.Version, ["family"] = rule.Rule.Family.Identifier },
    };

    private static int RuleIndex(IReadOnlyList<RuleCitation> rules, Finding finding) =>
        rules.Select((rule, index) => (rule, index)).First(candidate => candidate.rule == finding.Citation).index;

    private JsonObject Result(Finding finding, int ruleIndex, string artifact)
    {
        var citation = finding.Citation;
        var identity = citation.Rule.Identity;
        var result = new JsonObject
        {
            ["ruleId"] = identity.Id,
            ["ruleIndex"] = ruleIndex,
            ["level"] = citation.Level.Identifier,
            ["message"] = new JsonObject
            {
                ["text"] = wording.Message(identity, finding.Observation.Arguments.Values) + ". " + wording.Explanation(identity) + " (" + identity.Text() + ")",
            },
        };
        if (citation.Rule.Family == RuleFamily.Security)
        {
            result["properties"] = new JsonObject { ["owaspCategory"] = finding.Observation.Arguments.Values[0] };
        }
        result["locations"] = new JsonArray([.. finding.Observation.Locations.Values.Select(location => Place(location, artifact))]);
        return result;
    }

    private static JsonObject Place(Location location, string artifact) => new JsonObject
    {
        ["physicalLocation"] = new JsonObject
        {
            ["artifactLocation"] = new JsonObject { ["uri"] = artifact },
            ["region"] = new JsonObject { ["startLine"] = location.Line.Number },
        },
        ["logicalLocations"] = new JsonArray(new JsonObject
        {
            ["fullyQualifiedName"] = location.Site.Name,
            ["kind"] = location.Site.Kind == SiteKind.Operation ? "function" : "type",
        }),
    };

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
