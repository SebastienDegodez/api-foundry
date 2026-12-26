using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Forges;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What becomes of the trusted pipelines (EP-007) of an API that loses its owner and that a team claims (A4.4, A4.5): the authorisation is worth
/// something only while the team space that gave it owns the API, so the claim of another team never lets that pipeline read again.
/// </summary>
public sealed class ClaimedApiPipelinesTest : IAsyncLifetime
{
    private const string Payments = "acme-payments";
    private const string Pipelines = "/api/portal/apis/acme-payments/trusted-pipelines";
    private const string Contract = "/api/portal/apis/acme-payments/pipeline-contract";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-claimed-api-pipelines-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private EnterpriseServer forge = null!;

    public async ValueTask InitializeAsync()
    {
        forge = await EnterpriseServer.StartAsync(Stop);
        forge.Ids[TrustedPipelinesHost.Docs] = TrustedPipelinesHost.DocsId;
    }

    public async ValueTask DisposeAsync()
    {
        await forge.DisposeAsync();
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_pipeline_of_the_former_team_reads_nothing_after_another_team_claims_the_API_and_reads_again_once_it_comes_back(string mode)
    {
        await using var host = await AssignedToPaymentsAsync(mode);
        await host.AsAsync("ines", HttpMethod.Post, Pipelines, new { repository = TrustedPipelinesHost.Docs });
        var owned = await ReadsAsync(host);

        await host.AsAsync("thomas", HttpMethod.Delete, $"{AssignmentsReplica.Route}?api={Payments}");
        var ownerless = await ReadsAsync(host);
        var claim = await ClaimedAsync(host, "olga");
        var claimed = await ReadsAsync(host);
        await ValidatedAsync(host, claim);
        var given = await ReadsAsync(host);
        var (_, list) = await host.AsAsync("olga", HttpMethod.Get, Pipelines);

        await host.AsAsync("thomas", HttpMethod.Delete, $"{AssignmentsReplica.Route}?api={Payments}");
        await ValidatedAsync(host, await ClaimedAsync(host, "ines"));
        var back = await ReadsAsync(host);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK), (owned, ownerless, claimed, given, back));
        Assert.True(Docs(list).GetProperty("suspended").GetBoolean());
    }

    [Fact]
    public async Task The_team_that_received_the_API_revokes_what_the_former_one_authorised_for_good()
    {
        await using var host = await AssignedToPaymentsAsync("file");
        await host.AsAsync("ines", HttpMethod.Post, Pipelines, new { repository = TrustedPipelinesHost.Docs });
        await host.AsAsync("thomas", HttpMethod.Delete, $"{AssignmentsReplica.Route}?api={Payments}");
        await ValidatedAsync(host, await ClaimedAsync(host, "olga"));

        var (revoked, _) = await host.AsAsync("olga", HttpMethod.Delete, $"{Pipelines}/{TrustedPipelinesHost.Docs}");
        await host.AsAsync("thomas", HttpMethod.Put, AssignmentsReplica.Route, new { api = Payments, space = "payments-team" });

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (revoked, await ReadsAsync(host)));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static async Task<HttpStatusCode> ReadsAsync(TrustedPipelinesHost host) => (await host.AsPipelineAsync(HttpMethod.Get, Contract)).Status;

    private static JsonElement Docs(JsonElement list) =>
        list.GetProperty("pipelines").EnumerateArray().Single(pipeline => pipeline.GetProperty("repository").GetString() == TrustedPipelinesHost.Docs);

    private static async Task<string> ClaimedAsync(TrustedPipelinesHost host, string person)
    {
        var (status, mine) = await host.AsAsync(person, HttpMethod.Post, ClaimsReplica.Mine, new { api = Payments });
        Assert.Equal((HttpStatusCode.OK, "waiting"), (status, ClaimsReplica.Told(mine)));
        return mine.GetProperty("claim").GetProperty("id").GetString()!;
    }

    private static async Task ValidatedAsync(TrustedPipelinesHost host, string claim)
    {
        var (status, _) = await host.AsAsync("thomas", HttpMethod.Post, $"{ClaimsReplica.Answers}/{claim}/validation");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    /// <summary>An instance where acme-payments, imported from a repository no space has, was assigned to payments-team, and Olga administers checkout-team.</summary>
    private async Task<TrustedPipelinesHost> AssignedToPaymentsAsync(string mode)
    {
        var host = await new TrustedPipelinesHost(forge, PersonalTokenHost.StorageIn(folder.FullName, mode), clock).SeededAsync();
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of([new CatalogueEntry(
            new ServedApi(ApiIdentity.Of(Payments, "2.4.0"), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Common(), new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([new RepositoryName(Forge.GitHub, "acme/lost-api")], [])))))], clock.GetUtcNow()), Stop);
        var (role, _) = await host.AsAsync("thomas", HttpMethod.Put, "/api/admin/team-spaces/checkout-team/roles", new { kind = "person", name = "olga@acme.example", role = "administrator" });
        var (assigned, _) = await host.AsAsync("thomas", HttpMethod.Put, AssignmentsReplica.Route, new { api = Payments, space = "payments-team" });
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (role, assigned));
        return host;
    }
}
