using Foundry.Domain.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The languages Foundry offers without having called their client yet (FR-410): <c>foundry client generate --contract</c> writes
/// the client of the reference contract and that of the hostile one (FR-408) in a project, which compiles or loads whole once it
/// has the packages the command gives. The job « Kiota client » of the CI runs one language each (<c>Compiles=go</c>); no proof is
/// recorded, since no client calls a mock here.
/// </summary>
public abstract class KiotaProjectClientTests<TConsumer>(TConsumer project) : IClassFixture<TConsumer>, IDisposable
    where TConsumer : ProjectConsumer
{
    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        repository.Delete(recursive: true);
    }

    [Theory]
    [InlineData("reference/order-api-1.3.yaml", "order-api")]
    [InlineData("reference/kiota-client/acme-payments-2.3.0.yaml", "acme-payments")]
    [InlineData("hostile/codegen/hostile-api.yaml", "hostile-api")]
    public async Task The_project_compiles_with_the_client_and_the_packages_the_command_gives(string contract, string api)
    {
        var token = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, "go.mod"), GoConsumer.Module, token);
        File.Copy(SharedInfrastructure.Simulation(contract), Path.Combine(repository.FullName, "contract.yaml"));

        var run = await CliRun.In(repository.FullName, new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["PATH"] = ClientGenerateTests.MachinePath() },
            "client", "generate", api, "--contract", "contract.yaml", "--lang", project.Language.Value);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains((project.Oldest is { } oldest ? " for " + oldest + " or later" : "Its packages, as Kiota lists them"), run.Output, StringComparison.Ordinal);
        Assert.Contains(": " + project.Command + "\n", run.Output, StringComparison.Ordinal);
        var check = await project.CheckAsync(repository, ClientName.Of(new Domain.SharedKernel.ApiName(api), project.Language).Folder, token);
        Assert.True(check.ExitCode == 0, check.Output);
    }
}

[Trait("Category", "KiotaClient"), Trait("Compiles", "typescript")]
public sealed class TypeScriptProjectClientTests(TypeScriptConsumer project) : KiotaProjectClientTests<TypeScriptConsumer>(project);

[Trait("Category", "KiotaClient"), Trait("Compiles", "go")]
public sealed class GoProjectClientTests(GoConsumer project) : KiotaProjectClientTests<GoConsumer>(project);

[Trait("Category", "KiotaClient"), Trait("Compiles", "php")]
public sealed class PhpProjectClientTests(PhpConsumer project) : KiotaProjectClientTests<PhpConsumer>(project);

[Trait("Category", "KiotaClient"), Trait("Compiles", "ruby")]
public sealed class RubyProjectClientTests(RubyConsumer project) : KiotaProjectClientTests<RubyConsumer>(project);

[Trait("Category", "KiotaClient"), Trait("Compiles", "dart")]
public sealed class DartProjectClientTests(DartConsumer project) : KiotaProjectClientTests<DartConsumer>(project);
