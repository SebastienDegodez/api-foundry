using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The reader of Microcks (<c>/api/services</c>, <c>/api/jobs</c>) against the real Microcks of the run, without any real
/// account: it lists the imported APIs with the repository their importer reads and their labels, reads their contract,
/// reports a Microcks that does not answer as unavailable, and writes nothing. Ported from MicrocksContractsConnectorIT
/// and the importer tests of foundry-app (API ownership rule). Microcks never fetches a repository URL: the importer jobs
/// are declared, and the one that "fails" reads the reserved host <c>github.invalid</c>, which never resolves.
/// </summary>
public sealed class MicrocksImportedApisTests(SharedInfrastructure infrastructure)
{
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly HttpClient Http = new();

    [Fact]
    public async Task The_contract_read_is_the_one_imported_and_nothing_is_written_to_Microcks()
    {
        var token = TestContext.Current.CancellationToken;
        var order = SharedInfrastructure.Simulation("reference/order-api-1.3.yaml");
        infrastructure.Microcks.ImportAsMainArtifact(order);
        var url = infrastructure.Microcks.GetHttpEndpoint();
        var servicesBefore = await Http.GetStringAsync(new Uri(url, "api/services?page=0&size=200"), token);
        var reader = new MicrocksRestContracts(url, Timeout, MicrocksServiceAccount.Anonymous());

        Assert.Contains(ApiIdentity.Of("Order API", "1.3"), reader.ImportedApis().Select(imported => imported.Api));
        var contract = reader.ContractOf(ApiIdentity.Of("Order API", "1.3"));

        Assert.Equal(await File.ReadAllTextAsync(order, token), contract?.Content);
        Assert.Equal(servicesBefore, await Http.GetStringAsync(new Uri(url, "api/services?page=0&size=200"), token));
    }

    [Fact]
    public void A_Microcks_that_does_not_answer_is_unavailable()
    {
        var reader = new MicrocksRestContracts(new Uri("http://localhost:1"), TimeSpan.FromSeconds(2), MicrocksServiceAccount.Anonymous());

        Assert.Throws<MicrocksUnavailableException>(() => reader.ImportedApis());
        Assert.Throws<MicrocksUnavailableException>(() => reader.ContractOf(ApiIdentity.Of("Order API", "1.3")));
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

        var imported = reader.ImportedApis().Single(candidate => candidate.Api == ApiIdentity.Of("Ownership Order API", "1.0"));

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

        var imported = reader.ImportedApis().Single(candidate => candidate.Api == ApiIdentity.Of("Unlinked Claims API", "0.9"));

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

        var imported = reader.ImportedApis().Single(candidate => candidate.Api == ApiIdentity.Of("Draft Claims API", "1.0"));

        Assert.Empty(imported.Repositories);
        Assert.Empty(imported.UnlinkedRepositories);
    }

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
