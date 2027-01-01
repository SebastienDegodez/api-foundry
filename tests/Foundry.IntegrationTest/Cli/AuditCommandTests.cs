using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry audit</c> in a pipeline (E1.9, E1.19, E1.6; example 3 of the story « Auditer son contrat »): the four findings
/// of Order API 1.3 printed and written as <c>order-api.sarif</c>, exit code 2 for its errors; a contract without defect gives
/// a SARIF report without result and exit code 0.
/// </summary>
public sealed class AuditCommandTests : IDisposable
{
    private const string OrderApi = "reference/order-api-1.3-audit/order-api.yaml";
    private const string PaymentApi = "reference/payment-api-2.1-audit/payment-api.yaml";
    private const string CustomerAccounts = "reference/customer-accounts-1.0/openapi.yaml";

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-audit-command-").FullName;

    [Fact]
    public async Task The_audit_of_Order_API_prints_its_four_findings_writes_their_SARIF_report_and_exits_two()
    {
        var sarif = Path.Combine(directory, "order-api.sarif");

        var run = await CliRun.Of("audit", "--contract", OrderApi, "--sarif", sarif);

        Assert.True(run.ExitCode == 2, run.Errors);
        Assert.Equal(
            string.Join(
                "\n",
                "Order API 1.3, ruleset foundry v1",
                "error audit.references v1 POST /orders:20: Unresolved reference #/components/schemas/Adress",
                "error audit.error-responses v1 POST /orders:8: No 4xx response declared",
                "warning audit.examples v1 GET /orders/{orderId}:35: Missing examples",
                "warning audit.naming v1 GET /orders/{orderId}:38, GET /shipments:56: Inconsistent naming orderId / order_id",
                "4 findings: 2 errors, 2 warnings",
                "Written: " + sarif,
                string.Empty),
            run.Output);
        var results = JsonDocument.Parse(File.ReadAllText(sarif)).RootElement.GetProperty("runs")[0].GetProperty("results");
        Assert.Equal(4, results.GetArrayLength());
        Assert.Equal(OrderApi, results[0].GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString());
    }

    [Fact]
    public async Task A_contract_without_defect_gives_an_empty_report_and_exits_zero_in_French()
    {
        var sarif = Path.Combine(directory, "payment-api.sarif");

        var run = await CliRun.In(CliRun.French, "audit", "--contract", PaymentApi, "--sarif", sarif);

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.Contains("0 constats : 0 erreurs, 0 avertissements", run.Output, StringComparison.Ordinal);
        Assert.Equal(0, JsonDocument.Parse(File.ReadAllText(sarif)).RootElement.GetProperty("runs")[0].GetProperty("results").GetArrayLength());
    }

    // contract-audit.feature S16 (#616 AC-01), on the contract file: the 404 a resource named in the path makes expected
    [Fact]
    public async Task The_audit_names_the_expected_error_the_contract_does_not_declare_as_a_warning()
    {
        var english = await CliRun.Of("audit", "--contract", CustomerAccounts);
        var french = await CliRun.In(CliRun.French, "audit", "--contract", CustomerAccounts);

        Assert.True(english.ExitCode == 0, english.Errors);
        Assert.Contains("warning audit.expected-errors v1 GET /customers/by-siren/{siren}:8: 404 expected, not declared", english.Output, StringComparison.Ordinal);
        Assert.Contains("1 findings: 0 errors, 1 warnings", english.Output, StringComparison.Ordinal);
        Assert.Contains("avertissement audit.expected-errors v1 GET /customers/by-siren/{siren}:8 : 404 attendue, non déclarée", french.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_file_that_is_not_an_OpenAPI_3_contract_exits_one()
    {
        var swagger = Path.Combine(directory, "swagger.yaml");
        File.WriteAllText(swagger, "swagger: '2.0'\n");

        var run = await CliRun.Of("audit", "--contract", swagger);

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("the contract is not an OpenAPI 3.x document in YAML or JSON\n", run.Errors);
    }

    [Fact]
    public async Task A_contract_refused_before_being_read_says_why_instead_of_not_OpenAPI()
    {
        var twice = Path.Combine(directory, "twice.yaml");
        File.WriteAllText(twice, "openapi: 3.0.3\ninfo: {title: Twice, version: '1'}\npaths:\n  /a:\n    get: {}\n    get: {}\n");

        var run = await CliRun.In(CliRun.French, "audit", "--contract", twice);

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("le contrat est refusé avant d'être lu : il écrit deux fois la même clé dans un même objet (hors exemple)\n", run.Errors);
    }

    [Fact]
    public async Task A_contract_that_cannot_be_read_writes_no_report()
    {
        var sarif = Path.Combine(directory, "none.sarif");

        var run = await CliRun.Of("audit", "--contract", "missing.yaml", "--sarif", sarif);

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("file not readable or not writable: missing.yaml\n", run.Errors);
        Assert.False(File.Exists(sarif));
    }

    [Fact]
    public async Task A_report_that_cannot_be_written_is_a_file_error_after_the_findings_are_printed()
    {
        var sarif = Path.Combine(directory, "missing-folder", "order-api.sarif");

        var run = await CliRun.Of("audit", "--contract", OrderApi, "--sarif", sarif);

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("4 findings: 2 errors, 2 warnings", run.Output, StringComparison.Ordinal);
        Assert.Equal("file not readable or not writable: " + sarif + "\n", run.Errors);
    }

    [Fact]
    public async Task A_contract_outside_the_working_directory_is_located_by_its_file_URI()
    {
        var sarif = Path.Combine(directory, "outside.sarif");
        var contract = Path.GetFullPath(OrderApi, CliRun.Workspace);

        var run = await CliRun.In(directory, CliRun.English, "audit", "--contract", contract, "--sarif", sarif);

        Assert.True(run.ExitCode == 2, run.Errors);
        var uri = JsonDocument.Parse(File.ReadAllText(sarif)).RootElement.GetProperty("runs")[0].GetProperty("results")[0]
            .GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString();
        Assert.Equal(new Uri(contract).AbsoluteUri, uri);
    }

    [Fact]
    public async Task The_language_option_wins_over_LANG_and_the_report_stays_in_English()
    {
        var sarif = Path.Combine(directory, "language.sarif");

        var run = await CliRun.In(CliRun.English, "audit", "--contract", OrderApi, "--language", "fr", "--sarif", sarif);

        Assert.Contains("4 constats : 2 erreurs, 2 avertissements", run.Output, StringComparison.Ordinal);
        Assert.Contains("Unresolved reference", File.ReadAllText(sarif), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_security_rules_the_team_turned_on_stop_the_pipeline_and_are_in_the_SARIF_report()
    {
        var sarif = Path.Combine(directory, "team.sarif");
        var team = TeamWriting("version: 3\nsets: [security]\n");

        var run = await CliRun.Of("audit", "--contract", UnsecuredContract(), "--team-space", team, "--sarif", sarif);

        Assert.True(run.ExitCode == 2, run.Described);
        Assert.StartsWith("Open API 1, ruleset payments-team v3\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("error security.authentication v2 GET /status:5: Authentication missing (API2:2023)", run.Output, StringComparison.Ordinal);
        var results = JsonDocument.Parse(File.ReadAllText(sarif)).RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray().ToList();
        Assert.Equal(run.Output.Split('\n').Count(line => line.StartsWith("error ", StringComparison.Ordinal) || line.StartsWith("warning ", StringComparison.Ordinal)), results.Count);
        Assert.Contains(results, result => result.GetProperty("ruleId").GetString() == "security.authentication" && result.GetProperty("properties").GetProperty("owaspCategory").GetString() == "API2:2023");
    }

    [Fact]
    public async Task The_levels_of_the_team_apply_a_disabled_rule_gives_no_finding()
    {
        var team = TeamWriting("version: 2\nlevels:\n  audit.naming: disabled\n  audit.examples: error\n");

        var run = await CliRun.Of("audit", "--contract", OrderApi, "--team-space", team);

        Assert.Contains("ruleset payments-team v2", run.Output, StringComparison.Ordinal);
        Assert.Contains("error audit.examples v1", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("audit.naming", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_team_space_or_with_one_that_wrote_no_rules_the_built_in_ruleset_applies()
    {
        var alone = await CliRun.Of("audit", "--contract", UnsecuredContract());
        var withoutRules = await CliRun.Of("audit", "--contract", UnsecuredContract(), "--team-space", TeamWriting(null));

        Assert.Equal(0, alone.ExitCode);
        Assert.StartsWith("Open API 1, ruleset foundry v1\n", alone.Output, StringComparison.Ordinal);
        Assert.Equal((alone.ExitCode, alone.Output), (withoutRules.ExitCode, withoutRules.Output));
    }

    [Theory]
    [InlineData("levels: {audit.nameing: disabled}\n", "unknown set, rule or level audit.nameing in .foundry/rules/audit.yaml")]
    [InlineData("version: three\n", ".foundry/rules/audit.yaml not readable")]
    public async Task Rules_the_team_mistyped_are_refused_and_nothing_is_audited(string rules, string refusal)
    {
        var run = await CliRun.Of("audit", "--contract", OrderApi, "--team-space", TeamWriting(rules));

        Assert.Equal(1, run.ExitCode);
        Assert.StartsWith(refusal, run.Errors, StringComparison.Ordinal);
        Assert.Empty(run.Output);
    }

    [Theory]
    [InlineData("payments-taem")]
    [InlineData("reference")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task A_team_space_that_is_no_folder_holding_its_foundry_folder_is_a_usage_error(string folder)
    {
        var run = await CliRun.Of("audit", "--contract", OrderApi, "--team-space=" + folder);

        Assert.Equal((64, "--team-space needs an existing folder that holds .foundry/: \"" + folder + "\"\n", string.Empty), (run.ExitCode, run.Errors, run.Output));
    }

    /// <summary>The folder of payments-team, with these audit rules; without rules when none are given.</summary>
    private string TeamWriting(string? rules)
    {
        var team = Path.Combine(directory, "payments-team");
        var folder = Directory.CreateDirectory(Path.Combine(team, ".foundry", "rules")).FullName;
        if (rules is not null)
        {
            File.WriteAllText(Path.Combine(folder, "audit.yaml"), rules);
        }
        return team;
    }

    /// <summary>A contract clean under « foundry v1 », whose operation no security scheme covers.</summary>
    private string UnsecuredContract()
    {
        var contract = Path.Combine(directory, "open-api.yaml");
        File.WriteAllText(contract, "openapi: 3.0.3\ninfo: {title: Open API, version: '1'}\npaths:\n  /status:\n    get:\n      responses:\n        '200': {description: Up}\n        '400': {description: Refused}\n");
        return contract;
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
