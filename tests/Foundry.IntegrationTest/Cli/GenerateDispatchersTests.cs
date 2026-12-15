namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry generate</c> writes the APIMetadata file of the contract beside its examples, with the dispatchers it deduced
/// (#626), on the reference Contract Quotes 1.0 and the real adapters. The scenarios are those of
/// pipeline-dispatchers.feature (Foundry.UnitTest/PipelineGeneration), run here through the entry point.
/// </summary>
public sealed class GenerateDispatchersTests : IDisposable
{
    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-dispatchers-").FullName;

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

    // AC-07: the APIMetadata file of the API, already in its folder, is never rewritten (the merge comes with --merge-into, #624)
    [Fact]
    public async Task The_metadata_file_already_in_the_folder_is_not_rewritten()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Output, "examples")).FullName;
        var existing = Path.Combine(folder, "contract-quotes-1.0.metadata.yaml");
        const string Hand = "# written by hand\napiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\n";
        File.WriteAllText(existing, Hand);

        var run = await GenerateAsync("--language", "en");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(Hand, File.ReadAllText(existing));
        Assert.Contains("  examples/contract-quotes-1.0.metadata.yaml exists: not rewritten", run.Output.Split('\n'));
    }

    private Task<CliRun> GenerateAsync(params string[] language) =>
        CliRun.Of(
            [
                "generate", "--contract", TeamSpaces.Contract("contract-quotes-1.0"), "--team-space", TeamSpaces.Karim(workspace),
                "--output-directory", Output, "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values",
                .. language,
            ]);

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
