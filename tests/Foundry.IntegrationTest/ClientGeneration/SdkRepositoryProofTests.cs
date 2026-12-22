using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository Foundry initialises works as its CI runs it (EP-007, AC-02): the pinned Kiota writes the client of the
/// contract under <c>src/&lt;Client&gt;.Client/Generated/</c>, beside the files of the .NET model, all written as the pull
/// request holds them; then each step <c>run</c> of its own <c>.github/workflows/ci.yml</c>, read from the file the pull
/// request proposes, runs in order: the client published in Native AOT without a warning, and its tests passed against a
/// Microcks that Testcontainers starts with the contract of the repository, never another one. So for acme-payments 2.3.0,
/// whose test calls its nominal example, and for acme-ledger 1.0.0, whose contract has no example of a 2xx answer; a hostile
/// contract (quotes, line breaks, XML and a placeholder in its title and version, an operation named with a leading digit, an
/// integer in its path) builds its client and its tests, every warning an error. The tests of a contract whose path takes a
/// parameter of each type Kiota writes a typed indexer for call it on its mock with typed values. Run with the proof of Kiota (trait
/// <c>Category=KiotaProof</c>): it needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof")]
public sealed class SdkRepositoryProofTests : IDisposable
{
    private const string Hostile = "Hostile\" --> </Description><Evil/> {{Project}} \\\n# injected: true";

    private static readonly TimeSpan Step = TimeSpan.FromMinutes(15);

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("foundry-sdk-repository-");

    [Theory]
    [InlineData("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", "AcmePayments")]
    [InlineData("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml", "AcmeLedger")]
    public async Task The_repository_of_the_pull_request_runs_the_steps_of_its_own_CI(string api, string version, string contract, string client)
    {
        var token = TestContext.Current.CancellationToken;
        var files = await InitialisedAsync(api, version, contract, token);
        Assert.Contains($"\"descriptionLocation\": \"../../../contract/{contract.Replace("-" + version, string.Empty, StringComparison.Ordinal)}\"",
            Assert.Single(files.All, file => file.Path == $"src/{client}.Client/Generated/kiota-lock.json").Content, StringComparison.Ordinal);

        var steps = Steps(Assert.Single(files.All, file => file.Path == ".github/workflows/ci.yml").Content);
        Assert.Equal([$"dotnet publish tests/{client}.Client.AotCheck -c Release -r linux-x64 -o out/aot", $"dotnet test --project tests/{client}.Client.Tests -c Release"], steps);
        var published = await RunAsync(steps[0], token);
        Assert.True(published.ExitCode == 0, published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", published.Output);
        Assert.DoesNotContain(": warning ", published.Output, StringComparison.Ordinal);
        var tested = await RunAsync(steps[1], token);
        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.Contains("succeeded: 1", tested.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_repository_of_a_hostile_contract_builds_its_client_and_its_tests()
    {
        var token = TestContext.Current.CancellationToken;
        await InitialisedAsync(Hostile, "1.0\"\n<v>", "sdk-hostile-1.0.yaml", token);

        var built = await RunAsync("dotnet build tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests -c Release", token);

        Assert.True(built.ExitCode == 0, built.Output);
        Assert.DoesNotContain(": warning ", built.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_tests_of_the_repository_call_the_mock_with_a_typed_value_for_each_parameter_of_the_path()
    {
        var token = TestContext.Current.CancellationToken;
        var files = await InitialisedAsync("acme-settlements", "1.0", "sdk-typed-path-1.0.yaml", token);
        Assert.Contains(".Branches[Guid.Parse(\"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\")].Accounts[5000000000]",
            Assert.Single(files.All, file => file.Path.EndsWith("/MockTests.cs", StringComparison.Ordinal)).Content, StringComparison.Ordinal);

        var tested = await RunAsync("dotnet test --project tests/AcmeSettlements.Client.Tests -c Release", token);

        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.DoesNotContain(": warning ", tested.Output, StringComparison.Ordinal);
        Assert.Contains("succeeded: 1", tested.Output, StringComparison.Ordinal);
    }

    public void Dispose() => repository.Delete(recursive: true);

    /// <summary>The files of the pull request of the initialisation of this contract, written in the folder of the repository.</summary>
    private async Task<SdkFiles> InitialisedAsync(string api, string version, string contract, CancellationToken token)
    {
        var project = SdkProject.Of(new ApiName(api));
        var served = new SdkContract(ApiIdentity.Of(api, version),
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/" + contract), token));
        var projects = new KiotaSdkProjects((plan, folder, cancellation) => ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), folder, cancellation),
            new PinnedKiota());
        var files = (await projects.GeneratedAsync(project, served, token)).And(projects.CreatedOnce(project, served));
        foreach (var file in files.All)
        {
            var path = Path.Combine(repository.FullName, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, file.Content, token);
        }

        return files;
    }

    /// <summary>The command of each step of the job of the CI that runs one, in order.</summary>
    private static List<string> Steps(string ci)
    {
        var workflow = new YamlStream();
        workflow.Load(new StringReader(ci));
        var jobs = (YamlMappingNode)((YamlMappingNode)workflow.Documents[0].RootNode).Children[new YamlScalarNode("jobs")];
        return
        [
            .. jobs.Children.Values.Cast<YamlMappingNode>()
                .SelectMany(job => ((YamlSequenceNode)job.Children[new YamlScalarNode("steps")]).Children.Cast<YamlMappingNode>())
                .Where(step => step.Children.ContainsKey(new YamlScalarNode("run")))
                .Select(step => step.Children[new YamlScalarNode("run")].ToString().Trim()),
        ];
    }

    /// <summary>A command of the CI, run by bash in the folder of the repository with the dotnet of these tests, no MSBuild node left behind.</summary>
    private Task<ProcessRun> RunAsync(string command, CancellationToken token)
    {
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? Path.GetDirectoryName(host) + ":" : string.Empty;
        return ProcessRun.Of("bash", ["-c", $"export PATH=\"{dotnet}$PATH\" MSBUILDDISABLENODEREUSE=1; {command}"], repository.FullName, Step, token);
    }
}
