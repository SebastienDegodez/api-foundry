using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The reader of Microcks (<c>/api/services</c>, <c>/api/jobs</c>) against the real Microcks of the run, without any real
/// account: it lists the imported APIs with the repository their importer reads and their labels, reads their contract,
/// reports a Microcks that does not answer as unavailable, and writes nothing. The importers decide the API ownership
/// rule. Microcks never fetches a repository URL: the importer jobs are declared, and the one that "fails" reads the
/// reserved host <c>github.invalid</c>, which never resolves.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksImportedApisTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly HttpClient Http = new();

    [Fact]
    public async Task The_asynchronous_reads_answer_the_imported_services()
    {
        var token = TestContext.Current.CancellationToken;
        var api = ApiIdentity.Of("Order API", "1.3");
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"));
        var reader = new MicrocksRestContracts(infrastructure.Microcks.GetHttpEndpoint(), Timeout, MicrocksServiceAccount.Anonymous());

        Assert.Contains(api, (await reader.ImportedApisAsync(token)).Select(imported => imported.Api));
        Assert.Equal((await reader.ServedApisAsync(TestContext.Current.CancellationToken)).Select(imported => imported.Api), (await reader.ServedApisAsync(token)).Select(imported => imported.Api));
        Assert.NotNull(await reader.ContractOfAsync(api, token));
        Assert.Equal(await reader.ServiceOfAsync(api, TestContext.Current.CancellationToken), await reader.ServiceOfAsync(api, token));
    }

    [Fact]
    public async Task The_contract_read_is_the_one_imported_and_nothing_is_written_to_Microcks()
    {
        var token = TestContext.Current.CancellationToken;
        var order = SharedInfrastructure.Simulation("reference/order-api-1.3.yaml");
        infrastructure.Microcks.ImportAsMainArtifact(order);
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var servicesBefore = await Http.GetStringAsync(new Uri(url, "api/services?page=0&size=200"), token);
        var reader = new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous());

        Assert.Contains(ApiIdentity.Of("Order API", "1.3"), (await reader.ImportedApisAsync(token)).Select(imported => imported.Api));
        var contract = await reader.ContractOfAsync(ApiIdentity.Of("Order API", "1.3"), token);

        Assert.Equal(await File.ReadAllTextAsync(order, token), contract?.Content);
        Assert.Equal(servicesBefore, await Http.GetStringAsync(new Uri(url, "api/services?page=0&size=200"), token));
    }

    // The import date of the catalogue (EP-001-S01, FR-102): the date Microcks gives the service at its import.
    [Fact]
    public async Task An_API_carries_the_date_Microcks_imported_it()
    {
        var token = TestContext.Current.CancellationToken;
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"));
        var reader = new MicrocksRestContracts(infrastructure.Microcks.GetHttpEndpoint(), Timeout, MicrocksServiceAccount.Anonymous());

        var importedAt = (await reader.ImportedApisAsync(token)).Single(imported => imported.Api == ApiIdentity.Of("Order API", "1.3")).ImportedAt;

        Assert.InRange(importedAt ?? DateTimeOffset.MinValue, before, DateTimeOffset.UtcNow.AddSeconds(5));
    }

    [Fact]
    public async Task A_Microcks_that_does_not_answer_is_unavailable()
    {
        var token = TestContext.Current.CancellationToken;
        var reader = new MicrocksRestContracts(new Uri("http://localhost:1"), TimeSpan.FromSeconds(2), MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reader.ImportedApisAsync(token).AsTask());
        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reader.ContractOfAsync(ApiIdentity.Of("Order API", "1.3"), token).AsTask());
    }

    [Fact]
    public async Task An_API_has_the_repository_its_importer_reads_and_the_labels_of_its_service()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("ownership-order-api", "Ownership Order API"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(folder.Metadata("ownership-order-api-metadata", "Ownership Order API"));
        await new MicrocksImporters(url).DeclareAsync("https://github.com/payments/ownership-order-api/raw/main/ownership-order-api.yaml", "Ownership Order API", "1.0", cancellation: token);
        var reader = new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous());

        var imported = (await reader.ImportedApisAsync(token)).Single(candidate => candidate.Api == ApiIdentity.Of("Ownership Order API", "1.0"));

        Assert.Equal([new RepositoryName(Forge.GitHub, "payments/ownership-order-api")], imported.Repositories);
        Assert.Empty(imported.UnlinkedRepositories);
        Assert.Equal(["domain=orders", "status=GA"], imported.Labels);
    }

    [Fact]
    public async Task An_importer_whose_last_import_failed_leaves_its_repository_unlinked_to_the_API_it_may_import()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/unlinked-claims-api/contents/unlinked-claims-api-0.9.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("unlinked-claims-api-0.9", "Unlinked Claims API", "0.9"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync(importer, "Unlinked Claims API", "0.9", cancellation: token);
        await importers.ImportAgainAsync(importer, token);
        var warnings = new List<string>();
        var reader = new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous(), new ImporterRepositories(new Uri(GitHub), new Uri("https://dev.azure.com")), new Warnings(warnings));

        var imported = (await reader.ImportedApisAsync(token)).Single(candidate => candidate.Api == ApiIdentity.Of("Unlinked Claims API", "0.9"));

        Assert.Empty(imported.Repositories);
        Assert.Equal([new RepositoryName(Forge.GitHub, "payments/unlinked-claims-api")], imported.UnlinkedRepositories);
        Assert.DoesNotContain(warnings, warning => warning.Contains("github.invalid", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_importer_created_and_never_run_unlinks_nothing()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/draft-claims-api/contents/draft-claims-api.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("draft-claims-api", "Draft Claims API"));
        await new MicrocksImporters(url).CreateAsync(importer, "Draft Claims API importer", token);
        var reader = new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous(), new ImporterRepositories(new Uri(GitHub), new Uri("https://dev.azure.com")), new Warnings([]));

        var imported = (await reader.ImportedApisAsync(token)).Single(candidate => candidate.Api == ApiIdentity.Of("Draft Claims API", "1.0"));

        Assert.Empty(imported.Repositories);
        Assert.Empty(imported.UnlinkedRepositories);
    }

    [Fact]
    public async Task The_active_main_artifact_importers_name_the_repositories_of_each_forge_and_a_switched_off_one_still_does_alone()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/shop-api-1.0.yaml"));
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync("https://raw.githubusercontent.com/shop/shop-api/main/shop-api-1.0.yaml", "Shop API", "1.0", cancellation: token);
        await importers.DeclareAsync("https://github.com/Partners/Shop-API/raw/main/shop-api-1.0.yaml", "Shop API", "1.0", cancellation: token);
        await importers.DeclareAsync(
            "https://dev.azure.com/Contoso/Shop/_apis/git/repositories/Shop-API/items?path=/shop-api-1.0.yaml&versionDescriptor.version=main&api-version=7.1",
            "Shop API", "1.0", cancellation: token);
        await importers.DeclareAsync("https://github.com/other/shop-api/raw/main/shop-api-1.0.yaml", "Shop API", "1.0", active: false, cancellation: token);
        await importers.DeclareAsync("https://github.com/extras/shop-api/raw/main/shop-api-metadata.yaml", "Shop API", "1.0", mainArtifact: false, cancellation: token);
        await importers.DeclareAsync("https://raw.githubusercontent.com/payments/order-api/main/order-api.yaml", "Order API", "1.3", active: false, cancellation: token);

        var imported = await new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous()).ImportedApisAsync(token);
        var shop = imported.Single(api => api.Api == ApiIdentity.Of("Shop API", "1.0"));
        var order = imported.Single(api => api.Api == ApiIdentity.Of("Order API", "1.3"));

        Assert.Equal(
            new HashSet<RepositoryName>
            {
                new(Forge.GitHub, "shop/shop-api"),
                new(Forge.GitHub, "partners/shop-api"),
                new(Forge.AzureDevOps, "Contoso/Shop/Shop-API"),
            },
            shop.Repositories.ToHashSet());
        Assert.Equal(3, shop.Repositories.Count);
        Assert.Contains(new RepositoryName(Forge.GitHub, "payments/order-api"), order.Repositories);
    }

    [Fact]
    public async Task A_failed_import_drops_the_service_refs_and_the_repository_is_kept_as_unlinked()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/dropped-claims-api/contents/dropped-claims-api-0.9.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("dropped-claims-api-0.9", "Dropped Claims API", "0.9"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync(importer, "Dropped Claims API", "0.9", cancellation: token);
        await importers.ImportAgainAsync(importer, token);

        var job = await importers.JobAsync(importer, token);

        Assert.False(job.TryGetProperty("serviceRefs", out var refs) && refs.GetArrayLength() > 0);
        Assert.Equal(importer + " cannot be downloaded", job.GetProperty("lastImportError").GetString());
        Assert.True(job.GetProperty("mainArtifact").GetBoolean());
        Assert.True(job.GetProperty("active").GetBoolean());
        var imported = await Reader(url).ImportedApisAsync(token);
        var claims = imported.Single(api => api.Api == ApiIdentity.Of("Dropped Claims API", "0.9"));
        Assert.Empty(claims.Repositories);
        Assert.Equal([new RepositoryName(Forge.GitHub, "payments/dropped-claims-api")], claims.UnlinkedRepositories);
        Assert.DoesNotContain(imported.Where(api => api.Api != claims.Api), api => api.UnlinkedRepositories.Contains(new RepositoryName(Forge.GitHub, "payments/dropped-claims-api")));
    }

    [Fact]
    public async Task An_importer_that_never_ran_has_no_service_refs_and_no_error()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/idle-claims-api/contents/idle-claims-api.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("idle-claims-api", "Idle Claims API"));
        var importers = new MicrocksImporters(url);
        await importers.CreateAsync(importer, "Idle Claims API importer", token);

        var job = await importers.JobAsync(importer, token);

        Assert.False(job.TryGetProperty("serviceRefs", out _));
        Assert.False(job.TryGetProperty("lastImportError", out _));
    }

    [Fact]
    public async Task A_failed_importer_whose_file_no_service_carries_unlinks_no_API()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/ghost-api/contents/ghost-api.yaml";
        var ghost = new RepositoryName(Forge.GitHub, "payments/ghost-api");
        var importers = new MicrocksImporters(url);
        await importers.CreateAsync(importer, "Ghost API importer", token);
        await importers.ImportAgainAsync(importer, token);

        Assert.False(string.IsNullOrWhiteSpace((await importers.JobAsync(importer, token)).GetProperty("lastImportError").GetString()));
        Assert.DoesNotContain(await Reader(url).ImportedApisAsync(token), api => api.UnlinkedRepositories.Contains(ghost));
    }

    // Fail closed (API ownership rule): stopping a failed importer does not make its API common.
    [Fact]
    public async Task A_failed_importer_switched_off_afterwards_still_unlinks_its_API()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var importer = GitHub + "/repos/payments/paused-api/contents/paused-api.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("paused-api", "Paused API"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync(importer, "Paused API", "1.0", cancellation: token);
        await importers.ImportAgainAsync(importer, token);
        await importers.SwitchOffAsync(importer, token);

        var job = await importers.JobAsync(importer, token);

        Assert.False(job.GetProperty("active").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(job.GetProperty("lastImportError").GetString()));
        Assert.Equal(
            [new RepositoryName(Forge.GitHub, "payments/paused-api")],
            (await Reader(url).ImportedApisAsync(token)).Single(api => api.Api == ApiIdentity.Of("Paused API", "1.0")).UnlinkedRepositories);
    }

    [Fact]
    public async Task A_failed_active_importer_keeps_a_switched_off_importer_of_another_repository_from_deciding_the_owner_but_keeps_its_repository()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var stopped = GitHub + "/repos/shipping/handover-api/contents/handover-api.yaml";
        var failed = GitHub + "/repos/payments/handover-api/contents/handover-api.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("handover-api", "Handover API"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync(stopped, "Handover API", "1.0", active: false, cancellation: token);
        await importers.DeclareAsync(failed, "Handover API", "1.0", cancellation: token);
        await importers.ImportAgainAsync(failed, token);

        var handover = (await Reader(url).ImportedApisAsync(token)).Single(api => api.Api == ApiIdentity.Of("Handover API", "1.0"));

        Assert.Empty(handover.Repositories);
        Assert.Equal(
            [new RepositoryName(Forge.GitHub, "payments/handover-api"), new RepositoryName(Forge.GitHub, "shipping/handover-api")],
            handover.UnlinkedRepositories);
    }

    [Fact]
    public async Task A_failed_active_importer_of_an_unbound_repository_keeps_the_switched_off_importer_of_a_bound_one_as_unlinked()
    {
        var token = TestContext.Current.CancellationToken;
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var stopped = GitHub + "/repos/shipping/handoff-api/contents/handoff-api.yaml";
        var failed = GitHub + "/repos/someone/handoff-api/contents/handoff-api.yaml";
        using var folder = new TemporaryFolder();
        infrastructure.Microcks.ImportAsMainArtifact(folder.Contract("handoff-api", "Handoff API"));
        var importers = new MicrocksImporters(url);
        await importers.DeclareAsync(stopped, "Handoff API", "1.0", active: false, cancellation: token);
        await importers.DeclareAsync(failed, "Handoff API", "1.0", cancellation: token);
        await importers.ImportAgainAsync(failed, token);

        var handoff = (await Reader(url).ImportedApisAsync(token)).Single(api => api.Api == ApiIdentity.Of("Handoff API", "1.0"));

        Assert.Empty(handoff.Repositories);
        Assert.Equal(
            [new RepositoryName(Forge.GitHub, "someone/handoff-api"), new RepositoryName(Forge.GitHub, "shipping/handoff-api")],
            handoff.UnlinkedRepositories);
    }

    private static MicrocksRestContracts Reader(Uri url) =>
        new(url, Timeout, MicrocksServiceAccount.Anonymous(), new ImporterRepositories(new Uri(GitHub), new Uri("https://dev.azure.com")), new Warnings([]));

    private sealed class Warnings(List<string> said) : IImporterLog
    {
        public void Warn(string message) => said.Add(message);
    }

    /// <summary>A folder of one-operation OpenAPI contracts, in a file named after the API: Microcks takes the file name as the service's source artifact.</summary>
    private sealed class TemporaryFolder : IDisposable
    {
        private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("microcks-importers-");

        public string Contract(string file, string title, string version = "1.0")
        {
            var path = Path.Combine(folder.FullName, file + ".yaml");
            File.WriteAllText(path, $"openapi: 3.0.3\ninfo:\n  title: {title}\n  version: \"{version}\"\npaths:\n  /{file}:\n    get:\n      responses:\n        '200':\n          description: OK\n");
            return path;
        }

        /// <summary>The API metadata Microcks takes its labels from, imported as a secondary artifact.</summary>
        public string Metadata(string file, string title)
        {
            var path = Path.Combine(folder.FullName, file + ".yaml");
            File.WriteAllText(path, $"apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: {title}\n  version: '1.0'\n  labels:\n    domain: orders\n    status: GA\n");
            return path;
        }

        public void Dispose() => folder.Delete(recursive: true);
    }
}
