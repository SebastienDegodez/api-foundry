using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository Foundry initialises works as its CI runs it (EP-007, AC-02): the pinned Kiota writes the client of the
/// contract under <c>src/&lt;Client&gt;.Client/Generated/</c>, beside the files of the .NET model, all written as the pull
/// request holds them; then each step <c>run</c> of the job <c>build</c> of its own <c>.github/workflows/ci.yml</c>, read
/// from the file the pull request proposes, runs in order: the client published in Native AOT without a warning, and its tests passed against a
/// Microcks that Testcontainers starts with the contract of the repository, never another one, on GitHub as on Azure Repos. So for acme-payments 2.3.0,
/// whose test calls its nominal example, and for acme-ledger 1.0.0, whose contract has no example of a 2xx answer; a hostile
/// contract (quotes, line breaks, XML and a placeholder in its title and version, an operation named with a leading digit, an
/// integer in its path) builds its client and its tests, every warning an error. The tests of a contract whose path takes a
/// parameter of each type Kiota writes a typed indexer for call it on its mock with typed values. Run with the proof of Kiota (trait
/// <c>Category=KiotaProof</c>): it needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "csharp")]
public sealed class SdkRepositoryProofTests : IDisposable
{
    private const string Hostile = "Hostile\" --> </Description><Evil/> {{Project}} \\\n# injected: true";

    private readonly SdkRepositoryFolder repository = new(Forge.GitHub);

    [Theory]
    [InlineData("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", "AcmePayments")]
    [InlineData("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml", "AcmeLedger")]
    [InlineData("acme bookings coding: utf-7", "1.0.0", "acme-bookings-1.0.0.yaml", "AcmeBookingsCodingUtf7")]
    public async Task The_repository_of_the_pull_request_runs_the_steps_of_its_own_CI(string api, string version, string contract, string client) =>
        await RunsItsOwnCiAsync(repository, api, version, contract, client);

    // On Azure Repos: the job build of azure-pipelines.yml, whose test expects 201 and the refund rf_7Hk2Qa of the example.
    [Fact]
    public async Task The_repository_of_Azure_Repos_runs_the_steps_of_its_own_pipeline()
    {
        using var azure = new SdkRepositoryFolder(Forge.AzureDevOps);

        await RunsItsOwnCiAsync(azure, "acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", "AcmePayments");

        var tests = await File.ReadAllTextAsync(azure.Place("tests/AcmePayments.Client.Tests/MockTests.cs"), TestContext.Current.CancellationToken);
        Assert.Contains("rf_7Hk2Qa", tests, StringComparison.Ordinal);
        Assert.Contains("201", tests, StringComparison.Ordinal);
    }

    private static async Task RunsItsOwnCiAsync(SdkRepositoryFolder repository, string api, string version, string contract, string client)
    {
        var token = TestContext.Current.CancellationToken;
        var files = await repository.InitialisedAsync(api, version, contract, token);
        Assert.Contains($"\"descriptionLocation\": \"../../../{SdkProject.Of(new SdkTarget(new ApiName(api), ClientLanguage.CSharp)).Contract}\"",
            Assert.Single(files.All, file => file.Path == $"src/{client}.Client/Generated/kiota-lock.json").Content, StringComparison.Ordinal);

        var steps = repository.Steps(files, "build").Select(step => step.Command).ToList();
        Assert.Equal([$"dotnet publish tests/{client}.Client.AotCheck -c Release -r linux-x64 -o out/aot", $"dotnet test --project tests/{client}.Client.Tests -c Release"], steps);
        var published = await repository.RunAsync(steps[0], token);
        Assert.True(published.ExitCode == 0, published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", published.Output);
        Assert.DoesNotContain(": warning ", published.Output, StringComparison.Ordinal);
        var tested = await repository.RunAsync(steps[1], token);
        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.Contains("succeeded: 1", tested.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_repository_of_a_hostile_contract_builds_its_client_and_its_tests()
    {
        var token = TestContext.Current.CancellationToken;
        await repository.InitialisedAsync(Hostile, "1.0\"\n<v>", "sdk-hostile-1.0.yaml", token);

        var built = await repository.RunAsync("dotnet build tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests -c Release", token);

        Assert.True(built.ExitCode == 0, built.Output);
        Assert.DoesNotContain(": warning ", built.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_tests_of_the_repository_call_the_mock_with_a_typed_value_for_each_parameter_of_the_path()
    {
        var token = TestContext.Current.CancellationToken;
        var files = await repository.InitialisedAsync("acme-settlements", "1.0", "sdk-typed-path-1.0.yaml", token);
        Assert.Contains(".Branches[Guid.Parse(\"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\")].Accounts[5000000000]",
            Assert.Single(files.All, file => file.Path.EndsWith("/MockTests.cs", StringComparison.Ordinal)).Content, StringComparison.Ordinal);

        var tested = await repository.RunAsync("dotnet test --project tests/AcmeSettlements.Client.Tests -c Release", token);

        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.DoesNotContain(": warning ", tested.Output, StringComparison.Ordinal);
        Assert.Contains("succeeded: 1", tested.Output, StringComparison.Ordinal);
    }

    public void Dispose() => repository.Dispose();
}
