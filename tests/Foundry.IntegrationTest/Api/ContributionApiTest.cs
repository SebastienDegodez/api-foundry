using System.Net;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractScores;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Cli;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What Foundry and Microcks add to an API over HTTP, from the journal of the deliveries and Microcks to the answer: api-paiement,
/// which its administrator gave to paiements with an SDK repository, has an example a person reviewed for one of its two operations. Its owner team reads
/// the points of each need, another person the total, and nobody reads anything of an API deleted, or whose space is archived.
/// </summary>
public sealed class ContributionApiTest : IDisposable
{
    private const string Route = "/api/portal/apis/api-paiement/contribution";
    private const string Contract = "openapi: 3.0.3\\ninfo: { title: api-paiement, version: 1.0.0 }\\npaths:\\n  /soldes: { get: { responses: { '200': { description: ok } } } }\\n  /comptes: { get: { responses: { '200': { description: ok } } } }\\n";
    private const string Examples = """{"GET /soldes":[{"request":{"name":"solde"},"response":{"name":"solde","status":"200","content":"{}"}}]}""";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-contribution-");
    private readonly LocalAnswers microcks;
    private string examples = Examples;

    public ContributionApiTest() => microcks = new LocalAnswers(Answer);

    public void Dispose()
    {
        microcks.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task A_pass_counts_what_is_added_read_in_full_by_the_owner_team_and_in_total_by_the_others()
    {
        await using var replica = await SeededAsync();
        var (before, _) = await replica.SendAsync(HttpMethod.Get, Route, "GRP-INES");
        await PassAsync(replica);

        var (owner, detailed) = await replica.SendAsync(HttpMethod.Get, Route, "GRP-INES");
        var (other, total) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");
        var (unknown, _) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-inconnue/contribution", "checkout");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.NoContent), (before, owner, other, unknown));
        Assert.Equal("""{"earned":20,"possible":40,"needs":[{"need":"mock","earned":5,"possible":10},{"need":"reviewed-examples","earned":5,"possible":10},{"need":"compared-traffic","earned":0,"possible":10},{"need":"owner","earned":5,"possible":5},{"need":"typed-client","earned":5,"possible":5}],"moves":[],"trafficComparedAt":null}""",
            detailed.GetRawText());
        Assert.Equal("""{"earned":20,"possible":40,"needs":null,"moves":[],"trafficComparedAt":null}""", total.GetRawText());
    }

    // The traffic is counted by the pass, over the stores of the instance: api-paiement had calls an hour ago, without any divergence.
    [Fact]
    public async Task The_traffic_compared_by_a_pass_counts_and_stays_with_its_date_when_a_decision_can_no_longer_be_read()
    {
        await using var replica = await SeededAsync();
        var (space, hour) = (new TeamSpaceId("paiements"), CountedHour.Of(DateTimeOffset.UtcNow.AddHours(-1)));
        await replica.Services.GetRequiredService<IReplicaTrafficCountsRepository>().SaveAsync(ReplicaTrafficCounts.Recall(space, new ReplicaId("replica-1"), new CountedReceptions(
            new CountedPeriod(new CountingSince(DateTimeOffset.UtcNow.AddHours(-2)), DateTimeOffset.UtcNow),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(ApiIdentity.Of("api-paiement", "1.0.0"), hour), ApiTrafficCounts.Of(
                [KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(new OperationKey("GET /soldes")), new CallCount(3))]))]))), Token);
        await ObserveAsync(replica);
        await PassAsync(replica);
        var (_, compared) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");

        await File.WriteAllTextAsync(Path.Combine(folder.FullName, "paiements", "divergence-decisions.jsonl"), "{ torn\n", Token);
        await ObserveAsync(replica);
        await PassAsync(replica);
        var (_, after) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");

        Assert.Equal(30, compared.GetProperty("earned").GetInt32());
        Assert.NotNull(compared.GetProperty("trafficComparedAt").GetString());
        Assert.Equal(compared.GetRawText(), after.GetRawText());
    }

    // The example is imported between the two passes: the history, the card and the agent of each person tell it.
    [Fact]
    public async Task What_moved_between_two_passes_is_read_on_the_page_on_the_card_and_by_an_agent()
    {
        examples = "{}";
        await using var replica = await SeededAsync();
        await PassAsync(replica);
        examples = Examples;
        await PassAsync(replica);

        var (_, detailed) = await replica.SendAsync(HttpMethod.Get, Route, "GRP-INES");
        var (_, total) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");
        var (_, cards) = await replica.SendAsync(HttpMethod.Get, "/api/portal/scores", "checkout");
        var (_, found) = await replica.SendAsync(HttpMethod.Get, "/api/portal/search?q=paiement", "checkout");
        var (_, agent) = await replica.SendAsync(HttpMethod.Get, "/api/portal/agents/contract-score?api=api-paiement", "GRP-INES");
        var (_, otherAgent) = await replica.SendAsync(HttpMethod.Get, "/api/portal/agents/contract-score?api=api-paiement", "checkout");

        static string Told(JsonElement contribution) => string.Join(',', Assert.Single(contribution.GetProperty("moves").EnumerateArray()).EnumerateObject().Where(told => told.Name != "at").Select(told => told.Name + told.Value.GetRawText()));
        const string Total = """from{"earned":10,"possible":40},to{"earned":20,"possible":40},needs""";
        Assert.Equal(Total + "null", Told(total));
        Assert.Equal(Total + """[{"need":"mock","from":{"earned":0,"possible":10},"to":{"earned":5,"possible":10}},{"need":"reviewed-examples","from":{"earned":0,"possible":10},"to":{"earned":5,"possible":10}}]""", Told(detailed));
        Assert.Equal((detailed.GetRawText(), total.GetRawText()), (agent.GetProperty("contribution").GetRawText(), otherAgent.GetProperty("contribution").GetRawText()));
        Assert.Equal(("""{"earned":20,"possible":40}""", """{"earned":20,"possible":40}"""),
            (cards.GetProperty("scores")[0].GetProperty("contribution").GetRawText(), found.GetProperty("results")[0].GetProperty("score").GetProperty("contribution").GetRawText()));
    }

    // A link in the folder is refused, as anywhere in the state of the instance.
    [Fact]
    public async Task A_contribution_that_cannot_be_read_never_hides_the_score_from_an_agent()
    {
        await using var replica = await SeededAsync();
        await PassAsync(replica);
        var kept = Assert.Single(Directory.GetFiles(Path.Combine(folder.FullName, ".catalogue", "contributions")));
        File.Delete(kept);
        File.CreateSymbolicLink(kept, Assert.Single(Directory.GetFiles(Path.Combine(folder.FullName, ".catalogue", "scores"))));

        var (status, agent) = await replica.SendAsync(HttpMethod.Get, "/api/portal/agents/contract-score?api=api-paiement", "GRP-INES");

        Assert.Equal((HttpStatusCode.OK, "null"), (status, agent.GetProperty("contribution").GetRawText()));
        Assert.Equal("1.0.0", agent.GetProperty("score").GetProperty("version").GetString());
    }

    [Fact]
    public async Task Nobody_reads_it_signed_out()
    {
        await using var replica = await SeededAsync();
        await PassAsync(replica);
        using var client = replica.CreateClient();

        using var answer = await client.GetAsync(new Uri(Route, UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task A_deleted_API_shows_nothing_until_it_is_restored()
    {
        await using var replica = await SeededAsync();
        await PassAsync(replica);

        await replica.DeleteAsync();
        var (deleted, _) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");
        await replica.RestoreAsync();
        var (restored, _) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (deleted, restored));
    }

    // An API still assigned to an archived space has no owner: the company reads four facts of it, and no points.
    [Fact]
    public async Task An_API_of_an_archived_space_shows_nothing_until_the_space_is_restored()
    {
        await using var replica = await SeededAsync();
        await PassAsync(replica);
        var journal = replica.Services.GetRequiredService<ISpaceArchiveJournalGateway>();
        var by = new RoleTrace("Nadia", DateTimeOffset.UnixEpoch);

        await journal.ArchiveAsync(new RoleDecisionId(Guid.NewGuid()), (held, _) => held.Archive(new TeamSpaceId("paiements"), new ApisToTransfer([], 0), by), Token);
        var (archived, _) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");
        await journal.RestoreAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Restore(new TeamSpaceId("paiements"), by), Token);
        var (restored, _) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (archived, restored));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The catalogue of the last pass, and the example « solde » of api-paiement, reviewed by Lina, its pull request merged.</summary>
    private async Task<AssignmentsReplica> SeededAsync()
    {
        var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedDeletableAsync();
        var (journal, space, merged) = (replica.Services.GetRequiredService<IDeliveredExamplesJournalGateway>(), new TeamSpaceId("paiements"), new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero));
        var address = new Uri("https://github.example/acme/lost-api/pull/7");
        await journal.RecordAsync(space, new ExamplePullRequestOpened(
            new DeliveredExample(new ExampleSubject(ApiIdentity.Of("api-paiement", "1.0.0"), new ReviewItemKey(new OperationKey("GET /soldes"), new ItemName("solde"))),
                new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer("Lina"))),
            new PullRequestOpening(new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "acme/lost-api", "main"), new BranchName("foundry/7")),
                address, new PullRequestPin("7", new MergeCommit("c0ffee7"))), merged)), Token);
        await journal.SettleAsync(space, new PullRequestSettled(new PullRequestAddress(address.OriginalString), new PullRequestSettlement(Domain.Proposal.PullRequestState.Merged, merged)), Token);
        return replica;
    }

    /// <summary>What a pass of the catalogue writes of the traffic of its APIs.</summary>
    private static async Task ObserveAsync(AssignmentsReplica replica)
    {
        var (store, counted) = (replica.Services.GetRequiredService<ICatalogueStoreGateway>(), await replica.Services.GetRequiredService<ITrafficDivergencesGateway>().ReadUntilAsync(DateTimeOffset.UtcNow, Token));
        var seen = Assert.Single(counted.Apis);
        var traffic = TrafficDivergences.Of(new DivergenceCounts(seen.Breaking, seen.NonBreaking, seen.Accepted), seen.CheckedAt);
        await store.WriteAsync((await store.ReadAsync(Token))!.WithEach(entry => entry.Api.Identity == seen.Api ? entry.ObservedAs(counted.ReadWhole ? traffic : traffic.ReadInPart()) : entry), Token);
    }

    private static async Task PassAsync(AssignmentsReplica replica)
    {
        await replica.Services.GetRequiredService<ProjectApiExamplesUseCase>().HandleAsync(new ProjectApiExamplesCommand(PassId.New()), Token);
        await replica.Services.GetRequiredService<ProjectApiOperationsUseCase>().HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Token);
        await replica.Services.GetRequiredService<PlanScoringsUseCase>().HandleAsync(new PlanScoringsCommand(PassId.New()), Token);
        await replica.Services.GetRequiredService<RunScoringsUseCase>().HandleAsync(new RunScoringsCommand(PassId.New()), Token);
        await replica.Services.GetRequiredService<KeepContributionsUseCase>().HandleAsync(new KeepContributionsCommand(PassId.New()), Token);
    }

    /// <summary>What a Microcks that holds api-paiement alone answers, with an example of one of its operations.</summary>
    private (int Status, string Body) Answer(string target) => target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) => (200, """[{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"}]"""),
        _ when target.StartsWith("/api/services/", StringComparison.Ordinal) => (200, $$"""{"service":{"id":"s1","name":"api-paiement","version":"1.0.0","type":"REST"},"messagesMap":{{examples}}}"""),
        "/api/resources/service/s1" => (200, $$"""[{"type":"OPEN_API_SPEC","name":"openapi.yaml","mainArtifact":true,"content":"{{Contract}}"}]"""),
        _ => (200, "[]"),
    };
}
