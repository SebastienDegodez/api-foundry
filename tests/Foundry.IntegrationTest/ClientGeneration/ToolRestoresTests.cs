using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// Several SDK repositories restore the Kiota they pin at once on a machine that does not hold it yet, as the test classes of the
/// proof of Kiota do on a new CI machine. Run with that proof (trait <c>Category=KiotaProof</c>): it needs the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "csharp")]
public sealed class ToolRestoresTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-tool-restores-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task Repositories_that_restore_the_same_tool_at_once_all_get_it()
    {
        var token = TestContext.Current.CancellationToken;
        var machine = new[] { "NUGET_PACKAGES=" + Path.Combine(folder.FullName, "packages"), "DOTNET_CLI_HOME=" + Path.Combine(folder.FullName, "home") };
        var kiota = new PinnedKiota().Generator().Version.Value;
        var repositories = Enumerable.Range(1, 3).Select(_ => new SdkRepositoryFolder(Forge.AzureDevOps)).ToList();
        try
        {
            foreach (var repository in repositories)
            {
                Directory.CreateDirectory(repository.Place(".config"));
                await File.WriteAllTextAsync(repository.Place(".config/dotnet-tools.json"),
                    $$$$"""{"version":1,"isRoot":true,"tools":{"microsoft.openapi.kiota":{"version":"{{{{kiota}}}}","commands":["kiota"]}}}""", token);
            }

            var runs = await Task.WhenAll(repositories.Select(repository => repository.RunAsync(new CiStep("dotnet tool restore", machine), token)));

            Assert.All(runs, run => Assert.True(run.ExitCode == 0, run.Output));
        }
        finally
        {
            repositories.ForEach(repository => repository.Dispose());
        }
    }
}
