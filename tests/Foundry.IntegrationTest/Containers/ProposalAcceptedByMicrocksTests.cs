using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;
using Microcks.Testcontainers.Model;
using MicrocksTestResult = Microcks.Testcontainers.Model.TestResult;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// AC-04 of #615 against the real Microcks of the run: <c>foundry generate</c> runs on the three contracts of the
/// microcks-agentic-workflow repository (tests/Resources/reference/proposal-accepted-by-microcks), with the team
/// dictionaries of the issue's example 4 where a free text has no other source; the contract is imported as main artifact,
/// the examples the command line wrote as secondary artifact, and the mock Microcks serves from them is tested
/// <c>OPEN_API_SCHEMA</c> against the contract five times in a row: each of the five tests passes. Pastry needs no
/// dictionary (its texts come from the contract); claims-and-contracts needs only <c>type</c>, customer-accounts only
/// <c>name</c>: the booleans, the identifiers and the error codes are resolved from the contract alone.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ProposalAcceptedByMicrocksTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private const int Runs = 5;

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-proposal-microcks-").FullName;

    [Theory]
    [InlineData("pastry", "API Pastry - 2.0", "2.0.0", "")]
    [InlineData("claims-and-contracts", "Claims and contracts", "1.0.0", "type=water-damage")]
    [InlineData("customer-accounts", "Customer accounts", "1.0.0", "name=Boulangerie Martin")]
    public async Task The_proposal_passes_the_OPEN_API_SCHEMA_test_of_Microcks_five_times_in_a_row(string contract, string api, string version, string dictionaries)
    {
        var token = TestContext.Current.CancellationToken;
        var path = Path.Combine(directory, contract + ".yaml");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Containers", "proposal-accepted-by-microcks", contract + ".yaml"), path);
        var output = Path.Combine(directory, "build");

        var run = await CliRun.Of("generate", "--contract", path, "--team-space", TeamSpace(dictionaries), "--output-directory", output);

        Assert.True(run.ExitCode == 0, run.Described);
        var examples = Assert.Single(Directory.GetFiles(Path.Combine(output, "examples"), "*.examples.yaml"));
        infrastructure.Microcks.ImportAsMainArtifact(path);
        infrastructure.Microcks.ImportAsSecondaryArtifact(examples);
        var judgements = new List<MicrocksTestResult>();
        for (var attempt = 0; attempt < Runs; attempt++)
        {
            judgements.Add(await infrastructure.Microcks.TestEndpointAsync(
                new TestRequest
                {
                    ServiceId = api + ":" + version,
                    RunnerType = TestRunnerType.OPEN_API_SCHEMA,
                    TestEndpoint = "http://localhost:8080/rest/" + api.Replace(' ', '+') + "/" + version,
                    Timeout = TimeSpan.FromSeconds(10),
                },
                token));
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{api}: {judgements.Count(judgement => judgement.Success)}/{Runs} passed");
        Assert.All(judgements, judgement => Assert.True(judgement.Success, Failures(judgement) + "\n" + File.ReadAllText(examples)));
        Assert.All(judgements, judgement => Assert.NotEmpty(judgement.TestCaseResults));
    }

    /// <summary>A team space holding Karim's configuration (seed 4211) and one CSV dictionary per <c>field=value</c>.</summary>
    private string TeamSpace(string dictionaries)
    {
        var teamSpace = TeamSpaces.Karim(directory);
        var folder = Directory.CreateDirectory(Path.Combine(teamSpace, ".foundry", "dictionaries")).FullName;
        foreach (var dictionary in dictionaries.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var (field, value) = (dictionary[..dictionary.IndexOf('=', StringComparison.Ordinal)], dictionary[(dictionary.IndexOf('=', StringComparison.Ordinal) + 1)..]);
            File.WriteAllText(Path.Combine(folder, field + ".csv"), field + "\n" + value + "\n");
        }

        return teamSpace;
    }

    /// <summary>What Microcks refused, per operation and request.</summary>
    private static string Failures(MicrocksTestResult judgement) =>
        string.Join(
            "\n",
            judgement.TestCaseResults
                .Where(testCase => !testCase.Success)
                .SelectMany(testCase => testCase.TestStepResults.Select(step => $"{testCase.OperationName} {step.RequestName}: {step.Message}")));

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
