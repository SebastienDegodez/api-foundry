using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository Foundry initialises works as its CI runs it (EP-007, AC-02): the pinned Kiota writes the client of
/// acme-payments 2.3.0 under <c>src/AcmePayments.Client/Generated/</c>, beside the files of the .NET model, all written as the
/// pull request holds them; the steps of its <c>.github/workflows/ci.yml</c> then publish the client in Native AOT without
/// a warning and pass the tests of the client against a Microcks that Testcontainers starts with the contract of the
/// repository, never another one. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>): it needs the pinned Kiota
/// and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof")]
public sealed class SdkRepositoryProofTests : IDisposable
{
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(15);

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("foundry-sdk-repository-");

    [Fact]
    public async Task The_repository_of_the_pull_request_publishes_its_client_in_Native_AOT_and_passes_its_tests_on_the_mock_of_its_contract()
    {
        var token = TestContext.Current.CancellationToken;
        var project = SdkProject.Of(new ApiName("acme-payments"));
        var contract = new ServedClientContract(ApiIdentity.Of("acme-payments", "2.3.0"),
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), token));
        var projects = new KiotaSdkProjects((plan, folder, cancellation) => ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), folder, cancellation),
            new PinnedKiota());

        foreach (var file in (await projects.GeneratedAsync(project, contract, token)).And(projects.CreatedOnce(project, contract)).All)
        {
            var path = Path.Combine(repository.FullName, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, file.Content, token);
        }

        var published = await Dotnet(token, "publish", "tests/AcmePayments.Client.AotCheck", "-c", "Release", "-r", "linux-x64", "-o", "out/aot", "-nodeReuse:false");
        Assert.True(published.ExitCode == 0, published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", published.Output);
        Assert.DoesNotContain(": warning ", published.Output, StringComparison.Ordinal);
        var tested = await Dotnet(token, "test", "--project", "tests/AcmePayments.Client.Tests", "-c", "Release");
        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.Contains("succeeded: 1", tested.Output, StringComparison.Ordinal);
    }

    public void Dispose() => repository.Delete(recursive: true);

    private Task<ProcessRun> Dotnet(CancellationToken token, params string[] arguments) =>
        ProcessRun.Of(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet", arguments, repository.FullName, Step, token);
}
