using System.Net;
using System.Text.Json;
using Foundry.Api.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract audit routes of the HTTP host (EP-014-S05): audit-team audits Order API in Microcks and in its repository,
/// reads each finding with its rule, version and place, downloads them as SARIF; each team audits with its own rules;
/// another team space sees none of these audits (§11 Isolation).
/// </summary>
public sealed class ContractAuditApiTest
{
    private const string Groups = "audit-team,claims-team,payments-team,odd-rules-team";

    // AC-01 — Constat expliqué (FR-109), and AC-02 — Les quatre familles de règles.
    [Fact]
    public async Task The_audit_of_Order_API_gives_one_explained_finding_per_family()
    {
        using var host = new ContractAuditHost();

        var overview = await (await Audit(host, "audit-team")).JsonAsync();

        Assert.Equal("foundry v1", overview.GetProperty("ruleset").GetString());
        Assert.Empty(overview.GetProperty("disabledRules").EnumerateArray());
        Assert.Equal(["Order API 1.3 git 2 2", "Order API 1.3 microcks 2 2"],
            overview.GetProperty("contracts").EnumerateArray()
                .Select(contract => $"{contract.GetProperty("apiName").GetString()} {contract.GetProperty("apiVersion").GetString()} {contract.GetProperty("source").GetString()} {contract.GetProperty("errors").GetInt64()} {contract.GetProperty("warnings").GetInt64()}")
                .Order(StringComparer.Ordinal));
        var microcks = Contract(overview, "microcks");
        Assert.Equal("microcks:Order API-1.3.yaml", microcks.GetProperty("key").GetString());
        Assert.Equal("secondary", microcks.GetProperty("role").GetString());
        var design = Assert.Single(microcks.GetProperty("types").EnumerateArray());
        Assert.Equal(("design", 2, 2), (design.GetProperty("type").GetString(), design.GetProperty("errors").GetInt64(), design.GetProperty("warnings").GetInt64()));
        Assert.Equal(["design"], overview.GetProperty("types").Strings("type"));
        Assert.Equal("primary", Contract(overview, "git").GetProperty("role").GetString());
        Assert.EndsWith("Z", microcks.GetProperty("auditedAt").GetString(), StringComparison.Ordinal);

        var findings = await (await host.SendAsync(HttpMethod.Get, "/api/audits/findings?contract=" + Uri.EscapeDataString("microcks:Order API-1.3.yaml"), Groups, team: "audit-team")).JsonAsync();
        Assert.Equal("Order API", findings.GetProperty("apiName").GetString());
        Assert.Equal(["audit.references v1", "audit.error-responses v1", "audit.examples v1", "audit.naming v1"], findings.GetProperty("findings").Strings("citation"));
        Assert.Equal(["validity", "error-responses", "examples", "naming"], findings.GetProperty("findings").Strings("family"));
        Assert.Equal(["error", "error", "warning", "warning"], findings.GetProperty("findings").Strings("level"));
        Assert.Equal(["design", "design", "design", "design"], findings.GetProperty("findings").Strings("type"));
        var first = findings.GetProperty("findings")[0];
        Assert.Equal(["#/components/schemas/Adress"], first.GetProperty("arguments").Strings());
        Assert.Equal("POST /orders", first.GetProperty("places")[0].GetProperty("site").GetString());
        Assert.Equal("operation", first.GetProperty("places")[0].GetProperty("kind").GetString());
        Assert.Equal(20, first.GetProperty("places")[0].GetProperty("line").GetInt32());
        Assert.Equal(1, first.GetProperty("version").GetInt32());

        var listed = await (await host.SendAsync(HttpMethod.Get, "/api/audits", Groups, team: "audit-team")).JsonAsync();
        Assert.Equal(["design"], listed.GetProperty("types").Strings("type"));
        Assert.Equal(overview.GetProperty("contracts").GetArrayLength(), listed.GetProperty("contracts").GetArrayLength());
    }

    // AC-03 — Export SARIF (FR-119): the four findings with their location, in English whatever the person's language.
    [Fact]
    public async Task The_SARIF_report_holds_the_four_findings_with_their_location()
    {
        using var host = new ContractAuditHost();
        await Audit(host, "audit-team");

        var answer = await host.SendAsync(HttpMethod.Get, "/api/audits/sarif?contract=" + Uri.EscapeDataString("microcks:Order API-1.3.yaml"), Groups, language: "fr", team: "audit-team");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal("application/sarif+json", answer.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment; filename=\"order-api-1.3.sarif\"", string.Join(",", answer.Content.Headers.GetValues("Content-Disposition")));
        var results = Assert.Single((await answer.JsonAsync()).GetProperty("runs").EnumerateArray()).GetProperty("results");
        Assert.Equal(["audit.references", "audit.error-responses", "audit.examples", "audit.naming"], results.Strings("ruleId"));
        Assert.Equal("Unresolved reference #/components/schemas/Adress. The schema this $ref points to does not exist in the contract: consumers, code"
            + " generators and Microcks cannot read the operation as written. (audit.references v1)",
            results[0].GetProperty("message").GetProperty("text").GetString());
    }

    // AC-03 — Export SARIF (FR-119): the file is named by its API, never starting nor ending with a dash
    [Fact]
    public void The_SARIF_file_of_an_API_whose_name_starts_with_a_sign_is_named_without_dash_at_its_edges()
    {
        // The report is not read: only the API names the file.
        var audited = new ContractAudited(new ContractAudit(new AuditedContract(ApiIdentity.Of("(Order API)", "1.3!"), new ContractOrigin(SourceKind.File, "openapi.yaml")), null!),
            DateTimeOffset.UnixEpoch);

        Assert.Equal("order-api-1.3.sarif", ContractAuditEndpoints.FileName(audited));
    }

    // §11 Isolation: audit-team's audits exist, and another team space sees none of them.
    [Fact]
    public async Task Another_team_space_sees_none_of_these_audits()
    {
        using var host = new ContractAuditHost();
        await Audit(host, "audit-team");
        Assert.Equal(HttpStatusCode.OK, (await host.SendAsync(HttpMethod.Get, "/api/audits/findings?contract=git:openapi.yaml", Groups, team: "audit-team")).StatusCode);

        var listed = await (await host.SendAsync(HttpMethod.Get, "/api/audits", Groups, team: "claims-team")).JsonAsync();
        Assert.Empty(listed.GetProperty("contracts").EnumerateArray());
        Assert.Equal(string.Empty, listed.GetProperty("ruleset").GetString());
        var refusal = await (await host.SendAsync(HttpMethod.Get, "/api/audits/findings?contract=git:openapi.yaml", Groups, language: "fr", team: "claims-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");
        Assert.Equal("aucun audit du contrat git:openapi.yaml dans votre espace d'équipe", refusal.GetProperty("detail").GetString());
        await (await host.SendAsync(HttpMethod.Get, "/api/audits/sarif?contract=git:openapi.yaml", Groups, team: "claims-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");
        await (await host.SendAsync(HttpMethod.Get, "/api/audits/findings", Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");
    }

    // A request that names no contract asks for the audit of the contract « null ».
    [Theory]
    [InlineData("GET", "/api/audits/findings")]
    [InlineData("GET", "/api/audits/sarif")]
    [InlineData("GET", "/api/audits/correction")]
    [InlineData("POST", "/api/audits/correction/pull-request?digest=abc")]
    public async Task A_request_naming_no_contract_finds_no_audit(string method, string route)
    {
        using var host = new ContractAuditHost();
        await Audit(host, "audit-team");

        var refusal = await (await host.SendAsync(new HttpMethod(method), route, Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");

        Assert.Equal(["null"], refusal.GetProperty("parameters").Strings());
    }

    // §11 Innocuité: Microcks that does not answer does not stop the audit of the repository's contracts.
    [Fact]
    public async Task Microcks_that_does_not_answer_leaves_the_repository_contracts_audited()
    {
        using var host = new ContractAuditHost { MicrocksDown = true };

        var overview = await (await Audit(host, "audit-team")).JsonAsync();

        Assert.Equal(["microcks"], overview.GetProperty("unreached").Strings());
        Assert.Equal(["git"], overview.GetProperty("contracts").Strings("source"));
    }

    // TeamAuditRulesApiIT AC-01, AC-02, AC-03: each team its rules, the OWASP set, a rule turned off.
    [Fact]
    public async Task Each_team_audits_with_its_own_rules()
    {
        using var host = new ContractAuditHost();

        var rules = await (await host.SendAsync(HttpMethod.Get, "/api/audits/rules", Groups, team: "payments-team")).JsonAsync();
        Assert.Equal("payments-team v3", rules.GetProperty("ruleset").GetString());
        var all = rules.GetProperty("rules").EnumerateArray().ToList();
        Assert.Equal(["API1:2023", "API2:2023", "API3:2023", "API4:2023", "API5:2023", "API6:2023", "API7:2023", "API8:2023", "API9:2023", "API10:2023"],
            all.Where(rule => rule.GetProperty("family").GetString() == "security").Select(rule => rule.GetProperty("category").GetString()));
        Assert.Equal("disabled", all.Single(rule => rule.GetProperty("rule").GetString() == "audit.naming").GetProperty("setting").GetString());
        Assert.Equal(1, all[0].GetProperty("version").GetInt32());

        var payments = await (await Audit(host, "payments-team")).JsonAsync();
        Assert.Equal("payments-team v3", payments.GetProperty("ruleset").GetString());
        Assert.Equal(["audit.naming v1"], payments.GetProperty("disabledRules").Strings());
        var claims = await (await host.SendAsync(HttpMethod.Get, "/api/audits/rules", Groups, team: "claims-team")).JsonAsync();
        Assert.DoesNotContain("security", claims.GetProperty("rules").Strings("family"));
    }

    // E1.18: a misspelt rule refuses the audit and names the entry, in French too.
    [Fact]
    public async Task A_misspelt_rule_refuses_the_audit_and_names_the_entry()
    {
        using var host = new ContractAuditHost();

        var refusal = await (await Audit(host, "odd-rules-team")).AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "AuditRulesInvalid");
        Assert.Equal("unknown set, rule or level audit.nameing in .foundry/rules/audit.yaml, or a rule of a set not turned on: the sets are security, the levels"
            + " error, warning and disabled", refusal.GetProperty("detail").GetString());
        var french = await (await host.SendAsync(HttpMethod.Get, "/api/audits/rules", Groups, language: "fr", team: "odd-rules-team"))
            .AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "AuditRulesInvalid");
        Assert.Equal("jeu, règle ou niveau audit.nameing inconnu dans .foundry/rules/audit.yaml, ou règle d'un jeu non activé : le jeu est security, les niveaux"
            + " error, warning et disabled", french.GetProperty("detail").GetString());
        var listed = await (await host.SendAsync(HttpMethod.Get, "/api/audits", Groups, team: "odd-rules-team")).JsonAsync();
        Assert.Empty(listed.GetProperty("contracts").EnumerateArray());
    }

    [Fact]
    public async Task An_anonymous_caller_reads_no_audit()
    {
        using var host = new ContractAuditHost();

        Assert.Equal(HttpStatusCode.Unauthorized, (await host.SendAsync(HttpMethod.Get, "/api/audits", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.SendAsync(HttpMethod.Post, "/api/audits", null)).StatusCode);
    }

    internal static Task<HttpResponseMessage> Audit(ContractAuditHost host, string team) =>
        host.SendAsync(HttpMethod.Post, "/api/audits", Groups, team: team);

    internal static JsonElement Contract(JsonElement overview, string source) =>
        overview.GetProperty("contracts").EnumerateArray().Single(contract => contract.GetProperty("source").GetString() == source);
}
