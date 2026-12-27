using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The contracts the SDK repositories follow on Azure Repos, and the start of the pipeline of those of Azure DevOps (EP-007), against the server a test holds
/// (<see cref="AzureDevOpsServer"/>): the commits of the file, its bytes at one of them, the pipeline of the regeneration found or created, then run on the
/// default branch; then the whole pass of the catalogue, from what Microcks imported to one run per version.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsSdkContractsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IAsyncLifetime
{
    private const string Later = "4a0d3b21c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7";
    private const string Hash = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Regeneration = "azure-pipelines-regenerate.yml";
    private const string CreatePipeline = "POST pipelines";
    private const string Run = "POST runs";

    private static readonly ContractSource Source = new(Azure(AzureDevOpsServer.ContractRepository), new RepositoryPath(AzureDevOpsServer.ContractPath));
    private static readonly SdkRepository Sdk = new(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp), Azure(AzureDevOpsServer.SdkRepository));
    private static readonly ContractRevision Revision = new(new ApiVersion("2.4.0"), new ContractOrigin(Source, new ContractCommit(Hash)));

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-azure-contracts-");
    private AzureDevOpsServer server = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        server = await AzureDevOpsServer.StartAsync(PipelinesIssuerSimulation.AddressOf(infrastructure), Token);
        Initialised("2.3.0");
    }

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData(null, "", "")]
    [InlineData("release/v2", "branch", "release/v2")]
    [InlineData("refs/tags/v2.4.0", "tag", "v2.4.0")]
    [InlineData(Hash, "commit", Hash)]
    public async Task The_last_commits_of_the_file_are_read_at_the_version_the_importer_names(string? revision, string kind, string version)
    {
        server.Commits[(AzureDevOpsServer.ContractRepository, AzureDevOpsServer.ContractPath, kind, version)] = [Later, Hash];

        Assert.Equal([Later, Hash], (await Contracting().CommitsOfAsync(Source, revision, Token)).Select(commit => commit.Value));
    }

    [Fact]
    public async Task The_file_is_given_byte_for_byte()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("openapi: 3.0.3\r\n# é\r\n"), 0xE9];
        server.Files[(AzureDevOpsServer.ContractRepository, Hash, AzureDevOpsServer.ContractPath)] = bytes;

        Assert.Equal(bytes, await Contracting().FileAtAsync(Revision.Origin, Token));
    }

    [Fact]
    public async Task What_Azure_DevOps_does_not_hold_is_nothing()
    {
        var elsewhere = new ContractSource(Azure("contoso/payments/unknown"), Source.Path);

        Assert.Empty(await Contracting().CommitsOfAsync(Source, "gone", Token));
        Assert.Null(await Contracting().FileAtAsync(Revision.Origin, Token));
        Assert.Empty(await Contracting().CommitsOfAsync(elsewhere, null, Token));
        Assert.Null(await Contracting().IdentityOfAsync(elsewhere.Repository, Token));
        // The organisation is read, its pipeline is not there yet: no run is admitted before it is.
        const string Known = PipelinesIssuerSimulation.Contoso + "/" + AzureDevOpsServer.SdkId;
        Assert.Equal(new SdkRepositoryIdentity(Known, "main"), await Contracting().IdentityOfAsync(Sdk.Repository, Token));
        server.HoldTheRegeneration();
        Assert.Equal(new SdkRepositoryIdentity(Known, new RegenerationBranch("main", "1")), await Contracting().IdentityOfAsync(Sdk.Repository, Token));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task What_the_identity_may_not_read_is_nothing(int status)
    {
        server.Refused["GET commits"] = server.Refused["GET items"] = server.Refused["GET acme-payments-sdk-dotnet"] = status;

        Assert.Empty(await Contracting().CommitsOfAsync(Source, null, Token));
        Assert.Null(await Contracting().FileAtAsync(Revision.Origin, Token));
        if (status != 400)
        {
            Assert.Null(await Contracting().IdentityOfAsync(Sdk.Repository, Token));
        }
    }

    // Neither an answer that fails nor a token refused as a whole says that a commit does not exist.
    [Theory]
    [InlineData(401)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task An_Azure_DevOps_that_answers_nothing_is_unavailable_and_never_an_absence(int status)
    {
        server.Answers = status;

        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().CommitsOfAsync(Source, null, Token));
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().FileAtAsync(Revision.Origin, Token));
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().IdentityOfAsync(Sdk.Repository, Token));
        Assert.Equal(Domain.SharedKernel.Forge.AzureDevOps, (await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().StartAsync(Sdk, Revision, Token))).Forge);
    }

    // The pipeline is created once, of its own file, then found; the run names the contract, and no token.
    [Fact]
    public async Task The_pipeline_of_the_regeneration_is_created_once_then_run_on_the_default_branch_with_the_contract()
    {
        await Contracting().StartAsync(Sdk, Revision, Token);
        await Contracting().StartAsync(Sdk, Revision, Token);

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse($$"""{"id":1,"name":"acme-payments-sdk-dotnet-regenerate","path":"{{Regeneration}}","repository":"{{AzureDevOpsServer.SdkId}}"}"""), Assert.Single(server.Pipelines)));
        Assert.Equal([Regeneration, Regeneration], server.Runs.Select(run => run.Pipeline));
        Assert.All(server.Runs, run => Assert.True(JsonNode.DeepEquals(JsonNode.Parse(
            $$"""{"resources":{"repositories":{"self":{"refName":"refs/heads/main"} } },"templateParameters":{"contractRepository":"{{AzureDevOpsServer.ContractRepository}}","contractCommit":"{{Hash}}"} }"""), run.Body), run.Body.ToJsonString()));
    }

    // The pipeline of the checks is another file: it is never the one run.
    [Fact]
    public async Task The_pipeline_of_the_checks_is_not_the_one_run()
    {
        server.Pipelines.Enqueue(new JsonObject { ["id"] = 1, ["name"] = "acme-payments-sdk-dotnet", ["path"] = "azure-pipelines.yml", ["repository"] = AzureDevOpsServer.SdkId });

        await Contracting().StartAsync(Sdk, Revision, Token);

        Assert.Equal(Regeneration, Assert.Single(server.Runs).Pipeline);
    }

    [Theory]
    [InlineData(CreatePipeline, AzureDevOpsRight.CreatePipeline)]
    [InlineData(Run, AzureDevOpsRight.RunBuild)]
    public async Task A_right_missing_to_start_the_regeneration_is_named(string call, string right)
    {
        server.Refused[call] = 403;

        Assert.Equal([right], (await Assert.ThrowsAsync<SdkRepositoryRightMissingException>(() => Contracting().StartAsync(Sdk, Revision, Token))).Missing);
    }

    [Fact]
    public async Task A_start_Azure_DevOps_does_not_take_says_so()
    {
        var elsewhere = new SdkRepository(Sdk.Target, Azure("contoso/payments/unknown"));
        Assert.Equal(elsewhere.Repository, (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(() => Contracting().StartAsync(elsewhere, Revision, Token))).Repository);

        server.Refused[Run] = 400;
        Assert.Equal(Sdk.Repository, (await Assert.ThrowsAsync<SdkPipelineRefusedException>(() => Contracting().StartAsync(Sdk, Revision, Token))).Repository);
    }

    // AC-01, AC-02: the commit that declares the version imported, not the last one of the file; the version already followed is not started again.
    [Theory]
    [InlineData("_git/acme-payments-contract?path=/openapi/acme-payments.yaml&version=GBmain")]
    [InlineData("_apis/git/repositories/acme-payments-contract/items?path=/openapi/acme-payments.yaml&versionDescriptor.version=main&api-version=7.1")]
    public async Task A_new_version_in_force_on_Azure_Repos_starts_the_pipeline_of_the_SDK_repository_once(string address)
    {
        using var microcks = Microcks(address);
        Held(Later, "2.5.0");
        Held(Hash, "2.4.0");
        server.Commits[(AzureDevOpsServer.ContractRepository, AzureDevOpsServer.ContractPath, "branch", "main")] = [Later, Hash];
        await using var host = await HostAsync(microcks);

        await PassAsync(host);
        await PassAsync(host);

        Assert.Equal(Hash, Assert.Single(server.Runs).Body["templateParameters"]!["contractCommit"]!.GetValue<string>());
        Assert.Equal(("2.4.0", Hash), await host.FollowedAsync());
    }

    // AC-03: the start is lost, not the import: the contract stays readable for the nightly check, and no other start is sent.
    [Fact]
    public async Task A_start_that_is_lost_leaves_the_contract_to_the_nightly_check()
    {
        using var microcks = Microcks("_git/acme-payments-contract?path=/openapi/acme-payments.yaml&version=GBmain");
        Held(Hash, "2.4.0");
        server.Commits[(AzureDevOpsServer.ContractRepository, AzureDevOpsServer.ContractPath, "branch", "main")] = [Hash];
        server.Refused[Run] = 403;
        await using var host = await HostAsync(microcks);

        await PassAsync(host);
        server.Refused.Clear();
        await PassAsync(host);

        Assert.Empty(server.Runs);
        Assert.Equal(("2.4.0", Hash), await host.FollowedAsync());
        var bearer = PipelinesIssuerSimulation.TokenOf(server.Issuer, AzureDevOpsServer.SdkId, DateTimeOffset.UtcNow);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await host.WithAsync(bearer)).Status);
    }

    // A2.9: nothing is looked for nor started for a deleted API; the first pass after its restoration catches up.
    [Fact]
    public async Task The_version_imported_while_the_API_is_deleted_starts_the_pipeline_once_it_is_restored()
    {
        using var microcks = Microcks("_git/acme-payments-contract?path=/openapi/acme-payments.yaml&version=GBmain");
        Held(Hash, "2.4.0");
        server.Commits[(AzureDevOpsServer.ContractRepository, AzureDevOpsServer.ContractPath, "branch", "main")] = [Hash];
        await using var host = await HostAsync(microcks);
        await host.AsAsync("thomas", HttpMethod.Post, DeletionsReplica.Route, new { api = "acme-payments" });

        await PassAsync(host);
        var (asked, followed) = (server.Calls.Count, await host.FollowedAsync());
        await host.AsAsync("thomas", HttpMethod.Delete, DeletionsReplica.Route + "?api=acme-payments", new { });
        await PassAsync(host);

        Assert.Equal((0, null), (asked, followed));
        Assert.Single(server.Runs);
        Assert.Equal(("2.4.0", Hash), await host.FollowedAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2.4.0")]
    public async Task A_repository_without_the_first_code_or_already_on_the_version_is_not_started(string? initialised)
    {
        using var microcks = Microcks("_git/acme-payments-contract?path=/openapi/acme-payments.yaml&version=GBmain");
        server.Files.Clear();
        Held(Hash, "2.4.0");
        if (initialised is not null)
        {
            Initialised(initialised);
        }

        server.Commits[(AzureDevOpsServer.ContractRepository, AzureDevOpsServer.ContractPath, "branch", "main")] = [Hash];
        await using var host = await HostAsync(microcks);

        await PassAsync(host);

        Assert.Empty(server.Runs);
        Assert.Equal(("2.4.0", Hash), await host.FollowedAsync());
    }

    private static RepositoryName Azure(string name) => new(Domain.SharedKernel.Forge.AzureDevOps, name);

    private static Task PassAsync(AzureDevOpsSdkHost host) => ClientGenerationModule.FollowingPassOf(host.Services)(PassId.New(), Token);

    private Task<AzureDevOpsSdkHost> HostAsync(LocalAnswers microcks) =>
        new AzureDevOpsSdkHost(server, PersonalTokenHost.StorageIn(folder.FullName, "file"), TimeProvider.System, microcks.Address).SeededAsync();

    /// <summary>The default branch of the SDK repository holds the code of this version of the contract.</summary>
    private void Initialised(string version) => server.Files[(AzureDevOpsServer.SdkRepository, string.Empty, ".foundry/manifest.json")] =
        Encoding.UTF8.GetBytes($$"""{"api":"acme-payments","language":"csharp","contract":"{{version}}"}""");

    /// <summary>The file of the contract at this commit declares this version.</summary>
    private void Held(string commit, string version) =>
        server.Files[(AzureDevOpsServer.ContractRepository, commit, AzureDevOpsServer.ContractPath)] =
            Encoding.UTF8.GetBytes("openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: \"" + version + "\"\npaths: {}\n");

    /// <summary>A Microcks that holds acme-payments 2.4.0, imported from this address of Azure Repos.</summary>
    private static LocalAnswers Microcks(string address) => new(target => (200, target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) =>
            """[{"id":"1","name":"acme-payments","version":"2.4.0","type":"REST","metadata":{"createdOn":1766200000000}}]""",
        _ when target.StartsWith("/api/jobs?page=0", StringComparison.Ordinal) =>
            $$"""[{"id":"1","name":"payments","repositoryUrl":"https://dev.azure.com/contoso/payments/{{address}}","mainArtifact":true,"active":true,"serviceRefs":[{"serviceId":"1","name":"acme-payments","version":"2.4.0"}]}]""",
        _ when target.StartsWith("/api/keycloak", StringComparison.Ordinal) => """{"enabled":false}""",
        _ => "[]",
    }));

    private ISdkContractForge Contracting() =>
        AzureDevOpsAccess.Of(new Uri(server.Address), TimeSpan.FromSeconds(5), AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.WriteToken), "pat")).SdkContracts!;
}
