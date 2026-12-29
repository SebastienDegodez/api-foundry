using System.Diagnostics;
using Foundry.Application.ClientGeneration;
using Foundry.Cli;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Kiota the command line carries (EP-004-S14) is the one Foundry pins, proves and runs beside the server: the same
/// version, and the same files, lock included, as its official binary. The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
public sealed class KiotaLibraryTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("foundry-kiota-library-");

    // Kiota goes on for a while in this folder after a person interrupted it: a file it writes meanwhile stops a deletion.
    public void Dispose() => Assert.True(SpinWait.SpinUntil(Deleted, TimeSpan.FromSeconds(30)), $"{work.FullName} is still written to");

    private bool Deleted()
    {
        try
        {
            work.Delete(recursive: true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    // AC-01: a library updated without the pinned version, or the reverse, stops here.
    [Fact]
    public async Task The_library_is_at_the_version_Foundry_pins() =>
        Assert.Equal(new PinnedKiota().Generator().Version, await new KiotaLibrary().VersionAsync(TestContext.Current.CancellationToken));

    // AC-02
    [Theory]
    [InlineData("csharp", "reference/kiota-client/acme-payments-2.3.0.yaml")]
    [InlineData("python", "reference/kiota-client/acme-payments-2.3.0.yaml")]
    [InlineData("java", "reference/kiota-client/acme-payments-2.3.0.yaml")]
    [InlineData("csharp", "reference/kiota-client/acme-payments-2.3.0.yaml", "/payments/{paymentId}/refunds#POST")]
    [InlineData("python", "reference/kiota-client/acme-payments-2.3.0.yaml", "/payments/{paymentId}/refunds#POST")]
    [InlineData("java", "reference/kiota-client/acme-payments-2.3.0.yaml", "/payments/{paymentId}/refunds#POST")]
    [InlineData("csharp", "hostile/codegen/hostile-api.yaml")]
    [InlineData("python", "hostile/codegen/hostile-api.yaml")]
    [InlineData("java", "hostile/codegen/hostile-api.yaml")]
    [InlineData("typescript", "hostile/codegen/hostile-api.yaml")]
    [InlineData("go", "hostile/codegen/hostile-api.yaml")]
    [InlineData("php", "hostile/codegen/hostile-api.yaml")]
    [InlineData("ruby", "hostile/codegen/hostile-api.yaml")]
    [InlineData("dart", "hostile/codegen/hostile-api.yaml")]
    public async Task The_library_writes_the_files_of_the_official_binary(string language, string contract, params string[] operations)
    {
        var name = ClientName.Of(new ApiName("acme-payments"), ClientLanguage.Of(language));
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-payments", "2.3.0"), await File.ReadAllTextAsync(SharedInfrastructure.Simulation(contract), TestContext.Current.CancellationToken),
            language, name.ClassName, name.Namespace, name.Folder, ClientGenerateTests.Pinned())
        {
            ContractFile = new ContractFile(name, new ApiVersion("2.3.0")).RepositoryPath,
            IncludePaths = operations,
        };

        var binary = await FilesAsync(plan, new KiotaOnPath(ClientGenerateTests.MachinePath()), "binary");
        var library = await FilesAsync(plan, new KiotaLibrary(), "library");

        Assert.Contains(binary.Keys, file => file.EndsWith("kiota-lock.json", StringComparison.Ordinal));
        Assert.Equal(binary, library);
    }

    // Kiota ends well when it cannot read a contract: what it said is told, and the run is refused.
    [Fact]
    public async Task What_Kiota_says_of_a_contract_it_cannot_read_is_told()
    {
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-payments", "2.3.0"), "openapi: [", "csharp", "AcmePaymentsClient", "AcmePayments", "src/Generated/AcmePayments", ClientGenerateTests.Pinned())
        {
            ContractFile = "src/Generated/AcmePayments-2.3.0.openapi.yaml",
        };

        var refused = await Assert.ThrowsAsync<ClientGenerationFailedException>(() => FilesAsync(plan, new KiotaLibrary(), "unreadable"));

        Assert.NotEmpty(refused.Output);
    }

    // Kiota reads no interruption while it builds its model of a large contract, minutes at times: nobody waits for it.
    [Fact]
    public async Task A_person_who_interrupts_Kiota_does_not_wait_for_it()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "no named pipe among the files of Windows");
        using var person = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var run = NeverReadAsync(new KiotaLibrary(), person.Token);
        person.CancelAfter(TimeSpan.FromSeconds(1));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task A_generation_that_does_not_end_in_time_is_refused_with_the_time_it_had()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "no named pipe among the files of Windows");

        var refused = await Assert.ThrowsAsync<ClientGenerationFailedException>(() => NeverReadAsync(new KiotaLibrary(TimeSpan.FromSeconds(1)), TestContext.Current.CancellationToken));

        Assert.Equal(ClientGenerationFailedException.NotEnded, refused.ExitCode);
        Assert.EndsWith("kiota did not end within 00:00:01", refused.Output, StringComparison.Ordinal);
    }

    /// <summary>Kiota on a contract nobody writes: a named pipe holds it, without a word to the token, until this test lets it go.</summary>
    private async Task NeverReadAsync(KiotaLibrary kiota, CancellationToken cancellationToken)
    {
        var pipe = Path.Combine(work.FullName, "never.yaml");
        using (var made = Process.Start("mkfifo", [pipe]))
        {
            await made.WaitForExitAsync(TestContext.Current.CancellationToken);
        }
        var settings = new ClientGeneratorSettings("csharp", "never.yaml", "src/Generated/AcmePayments", "AcmePaymentsClient", "AcmePayments")
        {
            Version = new PinnedKiota().Generator().Version,
            IncludePaths = [],
            ExcludePaths = [],
        };
        try
        {
            await Task.Run(() => kiota.RunAsync(settings, work.FullName, cancellationToken), TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        }
        finally
        {
            await using var released = new FileStream(pipe, FileMode.Open, FileAccess.ReadWrite);
        }
    }

    private async Task<SortedDictionary<string, string>> FilesAsync(ApiClientPlanViewModel plan, IClientGeneratorGateway kiota, string name)
    {
        var repository = work.CreateSubdirectory(name).FullName;
        await ClientGenerationModule.GenerateAsync(plan, kiota, repository, TestContext.Current.CancellationToken);
        return new SortedDictionary<string, string>(Directory.EnumerateFiles(repository, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(repository, file), File.ReadAllText), StringComparer.Ordinal);
    }
}
