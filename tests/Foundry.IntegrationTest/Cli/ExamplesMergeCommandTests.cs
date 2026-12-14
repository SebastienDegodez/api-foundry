namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry generate --merge-into</c> and <c>--report-json</c> in the CI of a contracts repository laid out
/// <c>apis/&lt;api&gt;/&lt;api&gt;.examples.yaml</c> (story #624), on the contracts of the POC and the real adapters: the
/// new examples added to the API's examples file without changing a character of it, exit code 3 when nothing is new,
/// the report for a machine valid against its schema. The scenarios are those of examples-merge.feature
/// (Foundry.UnitTest/PipelineGeneration), run here through the entry point.
/// </summary>
public sealed class ExamplesMergeCommandTests : IDisposable
{
    private static readonly string Data = Path.Combine(CliRun.Workspace, "examples-merge");

    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-merge-").FullName;

    private readonly Lazy<string> teamSpace;

    public ExamplesMergeCommandTests() => teamSpace = new Lazy<string>(() => TeamSpaces.Karim(workspace));

    private string TeamSpace => teamSpace.Value;

    // Walking skeleton of S1_Karim fusionne la génération sans écraser le nominal corrigé à la main
    [Fact]
    public async Task Karims_pipeline_adds_the_new_examples_to_the_apis_examples_file_without_changing_the_persons_one()
    {
        var api = Repository("customer-accounts-person-file", "customer-accounts");
        var target = Path.Combine(api, "customer-accounts.examples.yaml");
        var person = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);

        var run = await CliRun.Of("generate", "--contract", Path.Combine(api, "openapi.yaml"), "--team-space", TeamSpace, "--merge-into", target);

        Assert.True(run.ExitCode == 0, run.Described);
        var merged = await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken);
        Assert.StartsWith(person, merged, StringComparison.Ordinal);
        Assert.Contains("\n    declared-error-404:\n", merged[person.Length..], StringComparison.Ordinal);
        Assert.DoesNotContain("\n    nominal:\n", merged[person.Length..], StringComparison.Ordinal);
        Assert.Contains("Written: " + target, run.Output, StringComparison.Ordinal);
    }

    /// <summary>A copy of the API's folder of a case of the POC, with its contract: the folder of the API.</summary>
    private string Repository(string state, string name)
    {
        var api = Path.Combine(workspace, "apis", name);
        Directory.CreateDirectory(api);
        foreach (var file in Directory.GetFiles(Path.Combine(Data, "toolkit-parity", state, name)))
        {
            File.Copy(file, Path.Combine(api, Path.GetFileName(file)));
        }
        File.Copy(Path.Combine(Data, "apis", name, "openapi.yaml"), Path.Combine(api, "openapi.yaml"));
        return api;
    }

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
