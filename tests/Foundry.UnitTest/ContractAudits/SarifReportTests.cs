using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractAudits;
using Json.Schema;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports SarifReportTest.java: the SARIF 2.1.0 log of an audit, validated against its schema (E1.19).</summary>
public sealed class SarifReportTests
{
    private static readonly JsonSchema Sarif = JsonSchema.FromText(
        Resources.Read("schema/sarif-schema-2.1.0.json").Replace("draft-04", "draft-07", StringComparison.Ordinal));

    private readonly SarifReport report = new(new TestWording());

    [Fact]
    public void AReportOfFourFindingsKeepsTheArtifactAndTheLinesOfEach()
    {
        var sarif = report.Write(Audit("reference/order-api-1.3-audit/order-api.yaml", "contracts/order-api.yaml"));

        Assert.True(IsValid(sarif));
        var run = Run(sarif);
        Assert.Equal(
            [
                "audit.references error contracts/order-api.yaml:20 POST /orders",
                "audit.error-responses error contracts/order-api.yaml:8 POST /orders",
                "audit.examples warning contracts/order-api.yaml:35 GET /orders/{orderId}",
                "audit.naming warning contracts/order-api.yaml:38 GET /orders/{orderId}, contracts/order-api.yaml:56 GET /shipments",
            ],
            run["results"]!.AsArray().Select(result => Result(result!)));
        Assert.Equal(
            "audit.references #/components/schemas/Adress. why audit.references (audit.references v1)",
            (string)run["results"]![0]!["message"]!["text"]!);
        Assert.Equal(
            ["audit.references v1 validity", "audit.error-responses v1 error-responses", "audit.examples v1 examples", "audit.naming v1 naming"],
            run["tool"]!["driver"]!["rules"]!.AsArray().Select(rule => (string)rule!["name"]! + " " + (string)rule["properties"]!["family"]!));
        Assert.Equal(3, (int)run["results"]![3]!["ruleIndex"]!);
    }

    [Fact]
    public void AContractWithoutDefectGivesARunWithoutResult()
    {
        var sarif = report.Write(Audit("reference/payment-api-2.1-audit/payment-api.yaml", "Payment API-2.1.yaml"));

        Assert.True(IsValid(sarif));
        Assert.Empty(Run(sarif)["results"]!.AsArray());
        Assert.Equal("foundry v1", (string)Run(sarif)["tool"]!["driver"]!["properties"]!["ruleset"]!);
    }

    [Fact]
    public void AFileOutsideTheWorkingDirectoryKeepsItsFileUriAndAPathWithASpaceIsEncoded()
    {
        var outside = report.Write(Audit("reference/order-api-1.3-audit/order-api.yaml", "file:///C:/work/order%20api.yaml"));
        var spaced = report.Write(Audit("reference/order-api-1.3-audit/order-api.yaml", "Order API-1.3.yaml"));

        Assert.True(IsValid(outside));
        Assert.Equal(["file:///C:/work/order%20api.yaml", "Order%20API-1.3.yaml"], [Uri(outside), Uri(spaced)]);
    }

    [Fact]
    public void ATeamRulesetNamesItsDisabledRulesAndEachSecurityResultItsOwaspCategory()
    {
        var outline = new YamlContractOutlines().Outline(Resources.Read("reference/claims-api-0.9-security/claims-api.yaml"));
        var ruleset = Ruleset.Of(new RuleIdentity("claims-team", 2), RuleChoices.Of(["security"], new Dictionary<string, string> { ["audit.naming"] = "disabled" }));
        var audit = new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(SourceKind.Git, "claims-api.yaml")), ruleset.Audit(outline));

        var sarif = report.Write(audit);

        Assert.True(IsValid(sarif));
        var run = Run(sarif);
        var properties = run["tool"]!["driver"]!["properties"]!;
        Assert.Equal(["claims-team v2", "audit.naming v1"], [(string)properties["ruleset"]!, (string)properties["disabledRules"]![0]!]);
        var results = run["results"]!.AsArray().Select(result => result!).ToList();
        Assert.Equal(
            Enumerable.Range(1, 10).Select(number => "API" + number + ":2023"),
            results.Where(result => ((string)result["ruleId"]!).StartsWith("security.", StringComparison.Ordinal)).Select(result => (string)result["properties"]!["owaspCategory"]!).Distinct());
        Assert.DoesNotContain(results.Where(result => !((string)result["ruleId"]!).StartsWith("security.", StringComparison.Ordinal)), result => result["properties"] is not null);
    }

    [Fact]
    public void TheSchemaRefusesALogThatIsNotSarif()
    {
        Assert.False(IsValid("{\"version\": \"2.0.0\", \"runs\": [{}]}"));
    }

    [Fact]
    public void TheSameAuditGivesTheSameBytes()
    {
        var audit = Audit("reference/order-api-1.3-audit/order-api.yaml", "Order API-1.3.yaml");

        Assert.Equal(report.Write(audit), report.Write(audit));
    }

    [Fact]
    public void TheLogIsWrittenAsJacksonDoesSoThatTheJavaAndDotnetCliShareTheirBytes()
    {
        var sarif = report.Write(Audit("reference/payment-api-2.1-audit/payment-api.yaml", "Payment API-2.1.yaml"));

        Assert.StartsWith("{\n  \"$schema\" : \"https://json.schemastore.org/sarif-2.1.0.json\",\n  \"version\" : \"2.1.0\",\n  \"runs\" : [ {\n", sarif, StringComparison.Ordinal);
        Assert.Contains("\"disabledRules\" : [ ]", sarif, StringComparison.Ordinal);
        Assert.EndsWith("  } ]\n}\n", sarif, StringComparison.Ordinal);
    }

    private static ContractAudit Audit(string resource, string artifact)
    {
        var outline = new YamlContractOutlines().Outline(Resources.Read(resource));
        return new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(SourceKind.Git, artifact)), Ruleset.Foundry().Audit(outline));
    }

    private static bool IsValid(string sarif) =>
        Sarif.Evaluate(JsonDocument.Parse(sarif).RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List }).IsValid;

    private static JsonNode Run(string sarif) => JsonNode.Parse(sarif)!["runs"]![0]!;

    private static string Uri(string sarif) => (string)Run(sarif)["results"]![0]!["locations"]![0]!["physicalLocation"]!["artifactLocation"]!["uri"]!;

    private static string Result(JsonNode result) =>
        (string)result["ruleId"]! + " " + (string)result["level"]! + " " + string.Join(", ", result["locations"]!.AsArray().Select(location => Location(location!)));

    private static string Location(JsonNode location)
    {
        var physical = location["physicalLocation"]!;
        return (string)physical["artifactLocation"]!["uri"]! + ":" + (int)physical["region"]!["startLine"]! + " " + (string)location["logicalLocations"]![0]!["fullyQualifiedName"]!;
    }

    private sealed class TestWording : IRuleWording
    {
        public string Title(RuleIdentity rule) => "title " + rule.Id;

        public string Message(RuleIdentity rule, IReadOnlyList<string> arguments) => rule.Id + " " + string.Join(' ', arguments);

        public string Explanation(RuleIdentity rule) => "why " + rule.Id;
    }
}
