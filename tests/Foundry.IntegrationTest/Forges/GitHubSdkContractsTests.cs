using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The contracts the SDK repositories follow, on GitHub as the GitHub App (EP-007), against the server a test holds
/// (<see cref="EnterpriseServer"/>): each read with a token limited to the repository of the contract and to
/// <c>contents: read</c>, the event that starts the CI of the SDK repository with a token limited to it and to
/// <c>contents: write</c>; then the whole pass of the catalogue, from what Microcks imported to one event per version.
/// </summary>
public sealed class GitHubSdkContractsTests : IAsyncLifetime
{
    private const string Later = "4a0d3b21c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7";
    private const string Hash = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";

    private static readonly RepositoryName Contracts = new(Forge.GitHub, EnterpriseServer.ContractRepository);
    private static readonly ContractSource Source = new(Contracts, new RepositoryPath(EnterpriseServer.ContractPath));
    private static readonly SdkRepository Sdk = new(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, EnterpriseServer.SdkRepository));
    private static readonly ContractRevision Revision = new(new ApiVersion("2.4.0"), new ContractOrigin(Source, new ContractCommit(Hash)));

    private EnterpriseServer server = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        server = await EnterpriseServer.StartAsync(Token);
        Initialised("2.3.0");
    }

    public ValueTask DisposeAsync() => server.DisposeAsync();

    [Fact]
    public async Task The_last_commits_of_the_file_are_read_on_the_branch_of_the_importer_by_a_token_that_reads_this_repository_alone()
    {
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "release/v2")] = [Later, Hash];
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, null)] = [Hash];

        Assert.Equal([Later, Hash], (await Contracting().CommitsOfAsync(Source, "release/v2", Token)).Select(commit => commit.Value));
        Assert.Equal([Hash], (await Contracting().CommitsOfAsync(Source, null, Token)).Select(commit => commit.Value));
        Assert.All(server.Tokens, token => AssertLimited(token, "acme-payments-api", "read"));
    }

    [Fact]
    public async Task The_file_is_given_byte_for_byte_whatever_its_size()
    {
        byte[] small = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("openapi: 3.0.3\r\n# é\r\n")];
        var large = Encoding.UTF8.GetBytes(new string('#', 1_200_000));
        server.Files[(EnterpriseServer.ContractRepository, Hash, EnterpriseServer.ContractPath)] = small;
        server.Files[(EnterpriseServer.ContractRepository, Later, EnterpriseServer.ContractPath)] = large;

        Assert.Equal(small, await Contracting().FileAtAsync(Revision.Origin, Token));
        Assert.Equal(large, await Contracting().FileAtAsync(new ContractOrigin(Source, new ContractCommit(Later)), Token));
    }

    [Fact]
    public async Task What_GitHub_does_not_hold_or_the_App_does_not_read_is_nothing()
    {
        var elsewhere = new ContractSource(new RepositoryName(Forge.GitHub, "payments-team/unknown"), Source.Path);

        Assert.Empty(await Contracting().CommitsOfAsync(Source, "gone", Token));
        Assert.Null(await Contracting().FileAtAsync(Revision.Origin, Token));
        Assert.Empty(await Contracting().CommitsOfAsync(elsewhere, null, Token));
        Assert.Null(await Contracting().IdentityOfAsync(elsewhere.Repository, Token));
        Assert.Equal(new SdkRepositoryIdentity("812734", "main"), await Contracting().IdentityOfAsync(Sdk.Repository, Token));
    }

    [Fact]
    public async Task The_event_names_the_contract_and_no_token_and_is_sent_by_a_token_of_the_SDK_repository_alone()
    {
        await Contracting().StartAsync(Sdk, Revision, Token);

        var (repository, body) = Assert.Single(server.Dispatches);
        Assert.Equal(EnterpriseServer.SdkRepository, repository);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(
            $$"""{"event_type":"foundry-contract","client_payload":{"api":"acme-payments","version":"2.4.0","repository":"{{EnterpriseServer.ContractRepository}}","commit":"{{Hash}}"} }"""), JsonNode.Parse(body)), body);
        AssertLimited(Assert.Single(server.Tokens), "acme-payments-sdk-dotnet", "write");
    }

    [Fact]
    public async Task An_event_GitHub_does_not_take_says_why()
    {
        var elsewhere = new SdkRepository(Sdk.Target, new RepositoryName(Forge.GitHub, "payments-team/unknown"));
        Assert.Equal(elsewhere.Repository, (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(() => Contracting().StartAsync(elsewhere, Revision, Token))).Repository);

        server.DispatchForbidden = true;
        await Assert.ThrowsAsync<SdkRepositoryRightMissingException>(() => Contracting().StartAsync(Sdk, Revision, Token));

        server.Down = true;
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().StartAsync(Sdk, Revision, Token));
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Contracting().CommitsOfAsync(Source, null, Token));
    }

    // AC-01, AC-03: from the import of Microcks to one event, the commit being the one of the version imported, not the last one.
    [Fact]
    public async Task A_new_version_in_force_starts_the_CI_of_the_SDK_repository_once()
    {
        using var microcks = Microcks();
        Held(Later, "2.5.0");
        Held(Hash, "2.4.0");
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Later, Hash];
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);

        await PassAsync(host);
        await PassAsync(host);

        Assert.Equal(Hash, JsonNode.Parse(Assert.Single(server.Dispatches).Body)!["client_payload"]!["commit"]!.GetValue<string>());
        Assert.Contains(Hash, Assert.Single(host.Followed()), StringComparison.Ordinal);
    }

    // A repository not initialised, or already on the version, has no CI to start: the version is followed all the same.
    [Theory]
    [InlineData(null)]
    [InlineData("2.4.0")]
    public async Task A_repository_without_the_first_code_or_already_on_the_version_is_not_started(string? initialised)
    {
        using var microcks = Microcks();
        server.Files.Clear();
        Held(Hash, "2.4.0");
        if (initialised is not null)
        {
            Initialised(initialised);
        }

        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Hash];
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);

        await PassAsync(host);

        Assert.Empty(server.Dispatches);
        Assert.Single(host.Followed());
    }

    // The trigger is lost, not the import: the contract stays readable for the scheduled check, and nothing is sent again.
    [Fact]
    public async Task A_trigger_the_forge_refuses_does_not_fail_the_pass_and_is_not_sent_again()
    {
        using var microcks = Microcks();
        Held(Hash, "2.4.0");
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Hash];
        server.DispatchForbidden = true;
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);

        await PassAsync(host);
        server.DispatchForbidden = false;
        await PassAsync(host);

        Assert.Empty(server.Dispatches);
        Assert.Single(host.Followed());
    }

    // The forge not answering keeps nothing: the version is told once it answers again.
    [Fact]
    public async Task A_version_whose_commit_cannot_be_read_is_followed_at_a_later_pass()
    {
        using var microcks = Microcks();
        Held(Hash, "2.4.0");
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Hash];
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);

        server.Down = true;
        await Assert.ThrowsAsync<AggregateException>(() => PassAsync(host));
        Assert.Empty(host.Followed());
        server.Down = false;
        await PassAsync(host);

        Assert.Single(server.Dispatches);
    }

    // A version no commit declares costs its search once, whatever the number of passes.
    [Fact]
    public async Task A_version_no_commit_declares_is_looked_for_once_in_a_while()
    {
        using var microcks = Microcks();
        Held(Hash, "2.3.0");
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Hash];
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);

        await PassAsync(host);
        var asked = server.Tokens.Count;
        await PassAsync(host);

        Assert.Equal((2, 2), (asked, server.Tokens.Count));
        Assert.Empty(host.Followed());
        Assert.Empty(server.Dispatches);
    }

    // The repository that holds the name now is not the one the first contract was imported for: nothing is sent to it, told once.
    [Fact]
    public async Task A_repository_created_again_under_the_same_name_receives_no_event()
    {
        using var microcks = Microcks();
        Held(Hash, "2.4.0");
        server.Commits[(EnterpriseServer.ContractRepository, EnterpriseServer.ContractPath, "main")] = [Hash];
        await using var host = await new SdkContractHost(server, microcks: microcks.Address).SeededAsync(Token);
        await host.ImportedAsync("2.3.0", Later, "openapi: 3.0.0\n"u8.ToArray(), Token);
        server.CreateAgain(EnterpriseServer.SdkRepository);

        var failed = await Assert.ThrowsAsync<AggregateException>(() => PassAsync(host));

        Assert.Contains(EnterpriseServer.SdkRepository, Assert.IsType<SdkRepositoryReplacedException>(Assert.Single(failed.InnerExceptions)).Message, StringComparison.Ordinal);
        await PassAsync(host);
        server.CreateAgain(EnterpriseServer.SdkRepository, 990002);
        await Assert.ThrowsAsync<AggregateException>(() => PassAsync(host));
        Assert.Single(host.Followed());
        Assert.Empty(server.Dispatches);
    }

    private static Task PassAsync(SdkContractHost host) => ClientGenerationModule.FollowingPassOf(host.Services)(PassId.New(), Token);

    private static void AssertLimited(string asked, string repository, string contents)
    {
        var token = JsonNode.Parse(asked)!;
        Assert.Equal([repository], token["repositories"]!.AsArray().Select(name => name!.GetValue<string>()));
        Assert.Equal([("contents", contents)], token["permissions"]!.AsObject().Select(right => (right.Key, right.Value!.GetValue<string>())));
    }

    /// <summary>The default branch of the SDK repository holds the code of this version of the contract.</summary>
    private void Initialised(string version) => server.Files[(EnterpriseServer.SdkRepository, string.Empty, ".foundry/manifest.json")] =
        Encoding.UTF8.GetBytes($$"""{"api":"acme-payments","language":"csharp","contract":"{{version}}"}""");

    /// <summary>The file of the contract at this commit declares this version.</summary>
    private void Held(string commit, string version) =>
        server.Files[(EnterpriseServer.ContractRepository, commit, EnterpriseServer.ContractPath)] =
            Encoding.UTF8.GetBytes("openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: \"" + version + "\"\npaths: {}\n");

    /// <summary>A Microcks that holds acme-payments 2.4.0, imported from the file of the repository of the contract.</summary>
    private LocalAnswers Microcks() => new(target => (200, target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) =>
            """[{"id":"1","name":"acme-payments","version":"2.4.0","type":"REST","metadata":{"createdOn":1766200000000}}]""",
        _ when target.StartsWith("/api/jobs?page=0", StringComparison.Ordinal) =>
            $$"""[{"id":"1","name":"payments","repositoryUrl":"{{server.Address}}/{{EnterpriseServer.ContractRepository}}/raw/main/{{EnterpriseServer.ContractPath}}","mainArtifact":true,"active":true,"serviceRefs":[{"serviceId":"1","name":"acme-payments","version":"2.4.0"}]}]""",
        _ when target.StartsWith("/api/keycloak", StringComparison.Ordinal) => """{"enabled":false}""",
        _ => "[]",
    }));

    private ISdkContractForge Contracting() =>
        GitHubAccess.Of(new Uri(server.Api), TimeSpan.FromSeconds(5), GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkContracts!;
}
