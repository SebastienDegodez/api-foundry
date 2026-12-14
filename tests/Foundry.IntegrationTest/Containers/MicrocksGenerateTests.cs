using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;
using Microcks.Testcontainers.Model;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// <c>foundry generate --contract microcks:&lt;API name&gt;:&lt;version&gt;</c> (E1.1, E1.6, principle 7 of the PRD) against the
/// real Microcks of the run: the Order API 1.0 contract is imported there and read by the command line from it; its
/// implementation, a Microcks mock that answers an object where the contract declares an array, is shown non-conforming
/// by a conformance test the test itself runs with the very examples the command line wrote: the command line runs no
/// conformance test and its exit code stays 0, since it reflects the artefacts only (S3 of pipeline-generation.feature).
/// An API Microcks does not hold ends with exit code 1.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksGenerateTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-generate-microcks-").FullName;

    [Fact]
    public async Task The_pipeline_succeeds_on_valid_artefacts_despite_a_non_conforming_implementation()
    {
        var token = TestContext.Current.CancellationToken;
        var order = Path.Combine(directory, "order-api-1.0.yaml");
        File.Copy(TeamSpaces.Contract("order-api-1.0"), order);
        var implementation = Path.Combine(directory, "order-api-implementation.yaml");
        File.Copy(TeamSpaces.Contract("order-api-implementation"), implementation);
        infrastructure.Microcks.ImportAsMainArtifact(order);
        infrastructure.Microcks.ImportAsMainArtifact(implementation);
        var output = Path.Combine(directory, "build");

        var run = await CliRun.In(
            CliRun.French,
            "generate",
            "--contract",
            "microcks:Order API:1.0",
            "--microcks-url",
            infrastructure.Microcks.GetHttpEndpoint().ToString(),
            "--team-space",
            TeamSpaces.Karim(directory),
            "--output-directory",
            output);

        var examples = Path.Combine(output, "examples", "order-api-1.0.examples.yaml");
        Assert.True(File.Exists(examples), run.Described);
        Assert.Contains(TeamSpaces.SummaryFrench, run.Output, StringComparison.Ordinal);
        infrastructure.Microcks.ImportAsSecondaryArtifact(examples);
        var conformance = await infrastructure.Microcks.TestEndpointAsync(
            new TestRequest
            {
                ServiceId = "Order API:1.0",
                RunnerType = TestRunnerType.OPEN_API_SCHEMA,
                TestEndpoint = "http://localhost:8080/rest/Order+API+implementation/1.0",
                Timeout = TimeSpan.FromSeconds(5),
            },
            token);
        Assert.False(conformance.Success, "Microcks finds the implementation non-conforming");
        Assert.NotEmpty(conformance.TestCaseResults);
        Assert.Equal(0, run.ExitCode);
    }

    [Fact]
    public async Task An_API_Microcks_does_not_hold_ends_with_exit_code_one_and_writes_nothing()
    {
        var output = Path.Combine(directory, "build");

        var run = await CliRun.Of("generate", "--contract", "microcks:No Such API:9.9", "--microcks-url", infrastructure.Microcks.GetHttpEndpoint().ToString(), "--team-space", TeamSpaces.Karim(directory), "--output-directory", output);

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("no API No Such API 9.9 imported in Microcks\n", run.Errors);
        Assert.False(Directory.Exists(output));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
