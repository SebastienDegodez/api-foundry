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

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
