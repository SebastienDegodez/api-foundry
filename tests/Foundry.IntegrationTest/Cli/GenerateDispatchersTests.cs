using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Json.Schema;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry generate</c> writes the APIMetadata file of the contract beside its examples, with the dispatchers it deduced
/// (#626), on the reference Contract Quotes 1.0 and the real adapters; with <c>--merge-into</c>, it adds the new
/// dispatchers to the APIMetadata file beside the API's examples file, nothing of it overwritten, and the report for a
/// machine gives each rule deduced, to review. The scenarios are those of pipeline-dispatchers.feature
/// (Foundry.UnitTest/PipelineGeneration), run here through the entry point.
/// </summary>
public sealed partial class GenerateDispatchersTests : IDisposable
{
    private const string Karims = "# Dispatchers set by Karim: keep them.\napiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\n"
        + "metadata:\n  name: Contract Quotes\n  version: \"1.0\"\noperations:\n  GET /contracts/{contractId}:\n    dispatcher: URI_PARTS # by hand\n    dispatcherRules: contractId\n";

    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-dispatchers-").FullName;

    private readonly Lazy<string> teamSpace;

    public GenerateDispatchersTests() => teamSpace = new Lazy<string>(() => TeamSpaces.Karim(workspace));

    private string Output => Path.Combine(workspace, "build");

    // Walking skeleton of S1_Karim obtient le fichier APIMetadata du contrat à côté de ses exemples
    [Fact]
    public async Task Karims_pipeline_writes_the_metadata_file_of_the_contract_beside_its_examples()
    {
        var run = await CliRun.Of(
            "generate", "--contract", TeamSpaces.Contract("contract-quotes-1.0"), "--team-space", TeamSpaces.Karim(workspace),
            "--output-directory", Output, "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values");

        Assert.True(run.ExitCode == 0, run.Described);
        var metadata = Path.Combine(Output, "examples", "contract-quotes-1.0.metadata.yaml");
        Assert.True(File.Exists(metadata), run.Described);
        Assert.StartsWith("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: Contract Quotes\n", File.ReadAllText(metadata), StringComparison.Ordinal);
    }

    // S5, S6 and S8: the report gives each rule in plain words, deduced, to review, and each declared error not generated
    // because no request of the contract tells it apart; no generated example is left unreached
    [Fact]
    public async Task The_report_gives_each_deduced_rule_to_review_and_each_error_no_request_reaches()
    {
        var run = await GenerateAsync("--language", "fr");

        Assert.True(run.ExitCode == 0, run.Described);
        var lines = run.Output.Split('\n').ToList();
        var heading = lines.IndexOf("Dispatchers déduits, à relire");
        Assert.True(heading > 0, run.Described);
        Assert.Equal(
            [
                "  GET /holders/{holderId} : JS",
                "    when header Authorization is missing → \"declared-error-401\"",
                "    when path holderId is one of \"holderId-1\" → \"nominal\"",
                "    otherwise → \"declared-error-404\"",
            ],
            lines.SkipWhile(line => line != "  GET /holders/{holderId} : JS").Take(4));
        Assert.Contains(
            "  POST /contracts/renewals : réponse 404 non générée, inatteignable dans un mock : aucun paramètre de chemin ne nomme la ressource, aucun identifiant inconnu ne l'atteint (déduit, à relire)",
            lines);
        Assert.DoesNotContain(lines, line => line.Contains("n'est pas atteint par sa propre requête", StringComparison.Ordinal));
        var metadata = File.ReadAllText(Path.Combine(Output, "examples", "contract-quotes-1.0.metadata.yaml"));
        Assert.DoesNotContain("renewals", metadata, StringComparison.Ordinal);
        Assert.DoesNotContain("ranks", metadata, StringComparison.Ordinal);
    }

    // S7: a dispatcher another APIMetadata file of the API's folder fixes is kept, and the report says where
    [Fact]
    public async Task A_dispatcher_another_metadata_file_fixes_is_kept_and_named_in_the_report()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Output, "examples")).FullName;
        var overrides = Path.Combine(folder, "contract-quotes-overrides.metadata.yaml");
        const string Fixed = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: Contract Quotes\n  version: \"1.0\"\n"
            + "operations:\n  GET /contracts/{contractId}:\n    dispatcher: URI_PARTS\n    dispatcherRules: contractId\n";
        File.WriteAllText(overrides, Fixed);

        var run = await GenerateAsync("--language", "en");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("  GET /contracts/{contractId} : dispatcher already set in contract-quotes-overrides.metadata.yaml, kept", run.Output.Split('\n'));
        var metadata = File.ReadAllText(Path.Combine(folder, "contract-quotes-1.0.metadata.yaml"));
        Assert.DoesNotContain("GET /contracts/{contractId}", metadata, StringComparison.Ordinal);
        Assert.Contains("GET /holders/{holderId}", metadata, StringComparison.Ordinal);
        Assert.Equal(Fixed, File.ReadAllText(overrides));
    }

    // AC-07: the APIMetadata file of the API, already in its folder, gets the new dispatchers, none of its characters changed
    [Fact]
    public async Task The_metadata_file_already_in_the_folder_gets_only_the_new_dispatchers()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Output, "examples")).FullName;
        var existing = Path.Combine(folder, "contract-quotes-1.0.metadata.yaml");
        File.WriteAllText(existing, Karims);

        var run = await GenerateAsync("--language", "en");

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = File.ReadAllText(existing);
        Assert.StartsWith(Karims, merged, StringComparison.Ordinal);
        Assert.Contains("GET /holders/{holderId}", merged[Karims.Length..], StringComparison.Ordinal);
        Assert.DoesNotContain("GET /contracts/{contractId}", merged[Karims.Length..], StringComparison.Ordinal);
        Assert.Contains("  GET /contracts/{contractId} : dispatcher already set in contract-quotes-1.0.metadata.yaml, kept", run.Output.Split('\n'));
        Assert.Contains("Written: " + existing, run.Output.Split('\n'));
    }

    // Walking skeleton of S10_Karim ajoute les dispatchers nouveaux au fichier APIMetadata de l'API sans en changer un caractère
    [Fact]
    public async Task Karims_pipeline_adds_the_new_dispatchers_to_the_apis_metadata_file_without_changing_his()
    {
        var (examples, metadata) = Api();
        File.WriteAllText(metadata, Karims);

        var run = await MergeAsync(examples);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = File.ReadAllText(metadata);
        Assert.StartsWith(Karims, merged, StringComparison.Ordinal);
        Assert.Contains("GET /holders/{holderId}", merged[Karims.Length..], StringComparison.Ordinal);
        Assert.DoesNotContain("GET /contracts/{contractId}", merged[Karims.Length..], StringComparison.Ordinal);
        Assert.Contains("Written: " + metadata, run.Output.Split('\n'));
        Assert.Contains("Written: " + examples, run.Output.Split('\n'));
    }

    // S11 and S13 through the entry point: the APIMetadata file is created beside the examples file, then nothing is new
    // for either file, both left as they are, and exit code 3 says so
    [Fact]
    public async Task Nothing_new_for_either_file_leaves_both_as_they_are_with_exit_code_3()
    {
        var (examples, metadata) = Api();
        var first = await MergeAsync(examples);
        Assert.True(first.ExitCode == 0, first.Described);
        Assert.StartsWith("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\n", File.ReadAllText(metadata), StringComparison.Ordinal);
        var before = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(examples, before);
        File.SetLastWriteTimeUtc(metadata, before);

        var run = await MergeAsync(examples);

        Assert.True(run.ExitCode == 3, run.Described);
        Assert.Equal(before, File.GetLastWriteTimeUtc(examples));
        Assert.Equal(before, File.GetLastWriteTimeUtc(metadata));
        Assert.Contains("Nothing new: " + examples + " is left as it is.", run.Output.Split('\n'));
        Assert.Contains("Nothing new: " + metadata + " is left as it is.", run.Output.Split('\n'));
    }

    // AC-07: nothing new for the examples but new dispatchers is not exit code 3, and each line names its file
    [Fact]
    public async Task New_dispatchers_alone_are_written_with_exit_code_0()
    {
        var (examples, metadata) = Api();
        Assert.True((await MergeAsync(examples)).ExitCode == 0);
        File.WriteAllText(metadata, Karims);

        var run = await MergeAsync(examples);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("Nothing new: " + examples + " is left as it is.", run.Output.Split('\n'));
        Assert.Contains("Written: " + metadata, run.Output.Split('\n'));
        Assert.StartsWith(Karims, File.ReadAllText(metadata), StringComparison.Ordinal);
    }

    // AC-07: the APIMetadata file beside the examples file names another version of the API: Microcks would not apply the
    // dispatchers merged into it to this one, so it is refused, left as it is, and nothing is written
    [Fact]
    public async Task A_metadata_file_of_another_version_of_the_api_is_refused_and_nothing_is_written()
    {
        var (examples, metadata) = Api();
        var older = Karims.Replace("version: \"1.0\"", "version: \"0.9\"", StringComparison.Ordinal);
        File.WriteAllText(metadata, older);

        var run = await MergeAsync(examples);

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Contains("cannot be merged as text", run.Errors, StringComparison.Ordinal);
        Assert.Equal(older, File.ReadAllText(metadata));
        Assert.False(File.Exists(examples));
    }

    // #986: the examples delivered before the states had an identifier of their own are never replaced, so the report still
    // says that they are not reached, and announces no identifier the file does not hold
    [Fact]
    public async Task States_already_delivered_on_one_identifier_are_still_reported_unreached()
    {
        var examples = Path.Combine(Directory.CreateDirectory(Path.Combine(workspace, "apis", "claims")).FullName, "claims.examples.yaml");
        Assert.True((await MergeClaimsAsync(examples)).ExitCode == 0);
        var metadata = Path.ChangeExtension(Path.ChangeExtension(examples, null), ".metadata.yaml");
        var text = File.ReadAllText(examples);
        var states = StateOfAClaim().Matches(text);
        Assert.Equal(3, states.Count);
        var own = states.Select(match => match.Groups[2].Value).ToList();
        File.WriteAllText(examples, StateOfAClaim().Replace(text, match => match.Groups[1].Value + own[0] + "\n"));
        File.Delete(metadata);

        var run = await MergeClaimsAsync(examples);

        var lines = run.Output.Split('\n');
        Assert.Contains("Nothing new: " + examples + " is left as it is.", lines);
        Assert.Equal(2, lines.Count(line => line.StartsWith("  GET /claims/{claimId} : example \"state.transitions status", StringComparison.Ordinal) && line.Contains("is not reached by its own request", StringComparison.Ordinal)));
        Assert.All(own.Skip(1), claim => Assert.DoesNotContain(claim, run.Output, StringComparison.Ordinal));
        Assert.DoesNotContain("GET /claims/{claimId}:", File.Exists(metadata) ? File.ReadAllText(metadata) : string.Empty, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"(state\.transitions status \w+:\s+request:\s+parameters:\s+claimId: )(CL-[0-9]{1,6})\n")]
    private static partial Regex StateOfAClaim();

    private Task<CliRun> MergeClaimsAsync(string examples) =>
        CliRun.Of(
            "generate", "--contract", TeamSpaces.Contract("claims-api-1.0-with-examples"), "--team-space", teamSpace.Value, "--merge-into", examples,
            "--technique", "nominal", "--technique", "declared-error", "--technique", "state-transitions", "--language", "en");

    // S9 and S12 through the entry point: the report for a machine gives per operation the dispatcher deduced, to review, the
    // dispatcher kept, the responses not generated with their reason, and the APIMetadata file merged into; valid against its schema
    [Fact]
    public async Task The_json_report_gives_each_dispatcher_deduced_to_review_and_each_response_not_generated()
    {
        var (examples, metadata) = Api();
        File.WriteAllText(metadata, Karims);
        var report = Path.Combine(workspace, "report.json");

        var run = await MergeAsync(examples, "--report-json", report);
        var schema = await CliRun.Of("generate", "--report-schema");

        Assert.True(run.ExitCode == 0, run.Described);
        var json = JsonNode.Parse(File.ReadAllText(report))!;
        var verdict = JsonSchema.FromText(schema.Output, new BuildOptions { SchemaRegistry = new SchemaRegistry() }).Evaluate(JsonDocument.Parse(json.ToJsonString()).RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(verdict.IsValid, json.ToJsonString());
        Assert.Equal(metadata, (string)json["metadataInto"]!);
        Assert.Equal([examples, metadata], json["written"]!.AsArray().Select(file => (string)file!));
        var holders = Operation(json, "GET /holders/{holderId}");
        Assert.Equal("JS", (string)holders["dispatcher"]!["kind"]!);
        Assert.Equal("deduced-to-review", (string)holders["dispatcher"]!["review"]!);
        Assert.Equal(
            ["when header Authorization is missing → \"declared-error-401\"", "when path holderId is one of \"holderId-1\" → \"nominal\"", "otherwise → \"declared-error-404\""],
            holders["dispatcher"]!["rule"]!.AsArray().Select(line => (string)line!));
        Assert.Contains(holders["notGenerated"]!.AsArray(), error => (string)error!["status"]! == "403" && (string)error["reason"]! == "CredentialValueUndefined");
        var contracts = Operation(json, "GET /contracts/{contractId}");
        Assert.Null(contracts["dispatcher"]);
        Assert.Equal("contract-quotes.metadata.yaml", (string)contracts["keptDispatcher"]!["file"]!);
        var renewals = Assert.Single(Operation(json, "POST /contracts/renewals")["notGenerated"]!.AsArray())!;
        Assert.Equal(("404", "NoPathParameter", "deduced-to-review"), ((string)renewals["status"]!, (string)renewals["reason"]!, (string)renewals["review"]!));
        Assert.Empty(Operation(json, "POST /contracts/renewals")["unreachableExamples"]!.AsArray());
    }

    private static JsonNode Operation(JsonNode report, string key) =>
        report["operations"]!.AsArray().Single(operation => (string)operation!["key"]! == key)!;

    /// <summary>The examples file and the APIMetadata file of the API's folder of a contracts repository, the folder created.</summary>
    private (string Examples, string Metadata) Api()
    {
        var api = Directory.CreateDirectory(Path.Combine(workspace, "apis", "contract-quotes")).FullName;
        return (Path.Combine(api, "contract-quotes.examples.yaml"), Path.Combine(api, "contract-quotes.metadata.yaml"));
    }

    private Task<CliRun> MergeAsync(string examples, params string[] more) =>
        CliRun.Of(
            [
                "generate", "--contract", TeamSpaces.Contract("contract-quotes-1.0"), "--team-space", teamSpace.Value,
                "--merge-into", examples, "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values",
                "--language", "en", .. more,
            ]);

    private Task<CliRun> GenerateAsync(params string[] language) =>
        CliRun.Of(
            [
                "generate", "--contract", TeamSpaces.Contract("contract-quotes-1.0"), "--team-space", TeamSpaces.Karim(workspace),
                "--output-directory", Output, "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values",
                .. language,
            ]);

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
