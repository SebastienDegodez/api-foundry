using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Foundry.Kiota;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Kiota the command line carries (EP-004-S14) is the one Foundry pins, proves and runs beside the server: the same
/// version, and the same files, lock included, as its official binary. The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
public sealed class KiotaLibraryTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("foundry-kiota-library-");

    public void Dispose() => work.Delete(recursive: true);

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

    // Kiota reads no interruption while it builds its model of a large contract, minutes for this one: nobody waits for it.
    [Fact]
    public async Task A_person_who_interrupts_a_large_generation_does_not_wait_for_it()
    {
        using var person = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var run = FilesAsync(Large(), new KiotaLibrary(), "interrupted", person.Token);
        person.CancelAfter(TimeSpan.FromSeconds(3));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken));

        Assert.Empty(Directory.EnumerateFiles(work.FullName, "*.openapi.yaml", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_generation_that_does_not_end_in_time_is_refused_with_the_time_it_had()
    {
        var refused = await Assert.ThrowsAsync<ClientGenerationFailedException>(() => FilesAsync(Large(), new KiotaLibrary(TimeSpan.FromSeconds(1)), "endless"));

        Assert.Equal(ClientGenerationFailedException.NotEnded, refused.ExitCode);
        Assert.EndsWith("kiota did not end within 00:00:01", refused.Output, StringComparison.Ordinal);
    }

    private static ApiClientPlanViewModel Large() => new(ApiIdentity.Of("acme-payments", "2.3.0"),
        "openapi: 3.0.3\ninfo: {title: acme-payments, version: 2.3.0}\npaths:\n" + string.Concat(Enumerable.Range(0, 5000).Select(path =>
            $"  /resource{path}/{{id}}/parts:\n    get:\n      operationId: read{path}\n      parameters: [{{name: id, in: path, required: true, schema: {{type: string}}}}]\n      responses: {{'200': {{description: ok, content: {{application/json: {{schema: {{type: object, properties: {{name{path}: {{type: string}}}}}}}}}}}}}}\n")),
        "csharp", "AcmePaymentsClient", "AcmePayments", "src/Generated/AcmePayments", ClientGenerateTests.Pinned())
    {
        ContractFile = "src/Generated/AcmePayments-2.3.0.openapi.yaml",
    };

    private async Task<SortedDictionary<string, string>> FilesAsync(ApiClientPlanViewModel plan, IClientGeneratorGateway kiota, string name, CancellationToken? interruption = null)
    {
        var repository = work.CreateSubdirectory(name).FullName;
        await ClientGenerationModule.GenerateAsync(plan, kiota, repository, interruption ?? TestContext.Current.CancellationToken);
        return new SortedDictionary<string, string>(Directory.EnumerateFiles(repository, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(repository, file), File.ReadAllText), StringComparer.Ordinal);
    }
}
