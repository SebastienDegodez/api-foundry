using System.Net;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The rule of the deletions (A2.9) where the host reads Microcks and GitHub, on the ports its own modules register: api-paiement is read, no
/// longer once it is deleted, and again once it is restored. Each test fails when its port is registered without the rule. Microcks and GitHub
/// answer over HTTP, so that nothing registered by the host is replaced.
/// </summary>
public sealed class DeletedApiWiringTest : IAsyncLifetime
{
    private const string Contract = "/api/microcks/apis/api-paiement/1.0.0";

    private static readonly ApiIdentity Payments = ApiIdentity.Of(DeletionsReplica.Api, "1.0.0");
    private static readonly SdkTarget Sdk = new(Payments.Name, ClientLanguage.CSharp);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-deleted-api-wiring-");
    private readonly LocalAnswers microcks = new(Answer);
    private EnterpriseServer forge = null!;

    public async ValueTask InitializeAsync() => forge = await EnterpriseServer.StartAsync(Stop);

    public async ValueTask DisposeAsync()
    {
        await forge.DisposeAsync();
        microcks.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task What_Microcks_holds_is_offered_without_the_deleted_API() => await ReadThenNotThenAgainAsync(async replica =>
    {
        var (_, listed) = await replica.SendAsync(HttpMethod.Get, "/api/microcks/apis", "GRP-INES");
        var (status, _) = await replica.SendAsync(HttpMethod.Get, Contract, "GRP-INES");
        var isListed = listed.GetRawText().Contains(DeletionsReplica.Api, StringComparison.Ordinal);
        Assert.Equal(isListed ? HttpStatusCode.OK : HttpStatusCode.NotFound, status);
        return isListed;
    });

    [Fact]
    public async Task The_examples_of_a_replay_are_not_read_for_the_deleted_API() => await ReadThenNotThenAgainAsync(async replica =>
        await Record.ExceptionAsync(async () => await replica.Services.GetRequiredService<IReplayExamplesGateway>().ExamplesOfAsync(Payments, Stop)) is null);

    [Fact]
    public async Task The_CI_of_its_SDK_is_known_no_more_once_the_API_is_deleted() => await ReadThenNotThenAgainAsync(async replica =>
        await replica.Services.GetRequiredService<ISdkRepositoryIdentitiesGateway>().ServingAsync(Sdk, Stop) is not null);

    /// <summary>The host registers the port once, by the first of these modules: each must hold the rule by itself.</summary>
    [Theory]
    [InlineData("design")]
    [InlineData("proposals")]
    public async Task Each_module_that_reads_Microcks_alone_leaves_the_deleted_API_out(string module)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings().Append(KeyValuePair.Create("foundry.decisions.directory", folder.FullName))
            .ToDictionary(setting => setting.Key.Replace('.', ':'), setting => (string?)setting.Value)).Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        await using var provider = (module == "design" ? services.AddDesignModule(configuration) : services.AddProposalModule(configuration)).BuildServiceProvider();
        var contracts = provider.GetRequiredService<IMicrocksContractsGateway>();
        Assert.Equal([Payments], (await contracts.ServedApisAsync(Stop)).Select(api => api.Api));

        await provider.GetRequiredService<IApiDeletionJournalGateway>().RecordAsync(new ApiDeletionDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(
            held.Delete(Payments.Name, ApiOwner.Common(), new OutsideReaders([], []), new ApiDeletionTrace("Nadia", DateTimeOffset.UnixEpoch))), Stop);

        Assert.Empty(await contracts.ServedApisAsync(Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private async Task ReadThenNotThenAgainAsync(Func<AssignmentsReplica, Task<bool>> reads)
    {
        await using var replica = new AssignmentsReplica(folder.FullName, Settings());
        await replica.SeedDeletableAsync();
        Assert.True(await reads(replica));

        await replica.DeleteAsync();
        Assert.False(await reads(replica));

        await replica.RestoreAsync();
        Assert.True(await reads(replica));
    }

    private Dictionary<string, string> Settings() => new()
    {
        ["foundry.microcks.url"] = microcks.Address,
        ["foundry.github-app.id"] = GitHubSimulation.AppId,
        ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
        ["foundry.github.url"] = forge.Api,
        ["foundry.public-url"] = SdkContractHost.Foundry,
    };

    /// <summary>What a Microcks that holds api-paiement alone answers, without an importer nor an example.</summary>
    internal static (int Status, string Body) Answer(string target) => target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) => (200, """[{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"}]"""),
        _ when target.StartsWith("/api/services/", StringComparison.Ordinal) => (200, """{"service":{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"},"messagesMap":{}}"""),
        "/api/resources/service/s1" => (200, """[{"type":"OPEN_API_SPEC","name":"openapi.yaml","mainArtifact":true,"content":"openapi: 3.0.3\ninfo: { title: api-paiement, version: 1.0.0 }\npaths:\n  /soldes: { get: { operationId: solde.lire, responses: { '200': { description: ok } } } }\n"}]"""),
        _ => (200, "[]"),
    };
}
