using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The subscriptions a team declares to an API at the entry point (EP-003-S07, FR-303, NFR-03):
/// <c>POST /api/portal/apis/{name}/subscriptions</c> writes the subscription of the caller's team in the <c>.foundry</c>
/// folder of its team space, <c>GET</c> names it beside the operation, <c>DELETE</c> withdraws it, and the notices the
/// projection at start leaves reach a team subscribed without traffic. The shared directory of the host holds what a last
/// pass kept: acme-payments v2.4.1 of payments-team, the comparison of v3.0.0 that pull request 42 proposes (reason
/// required in refunds.create, breaking), and the traffic kept for v2.4.1: refunds.create called by loyalty-service, which
/// the team space fidelite declares. Microcks is at an address where nothing answers, so the pass of the catalogue fails
/// and keeps the document as it is.
/// </summary>
public sealed class ConsumerSubscriptionsApiTest
{
    private const string Subscriptions = "/api/portal/apis/acme-payments/subscriptions";
    private const string Notices = "/api/consumer-notices";
    private static readonly DateTimeOffset Opened = new(2026, 12, 10, 9, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Karim voit checkout-team déclarée le 2026-12-10 à côté de loyalty-service vu dans le trafic sur la ligne refunds.create
    [Fact]
    public async Task S1_Walking_skeleton_a_team_declares_its_subscription_and_the_page_names_it_beside_the_operation()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team");
        request.Content = JsonContent.Create(new { operation = "refunds.create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ContractApiTest.Body(response);
        var declared = Assert.Single(Row(body, "POST /refunds").GetProperty("declared").EnumerateArray());
        Assert.Equal("checkout-team", declared.GetProperty("team").GetString());
        Assert.Equal("refunds.create", Assert.Single(body.GetProperty("mine").EnumerateArray()).GetProperty("operation").GetString());
        Assert.Contains("refunds.create", await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    // Q1: a team withdraws its subscription at any time
    [Fact]
    public async Task A_team_withdraws_its_subscription_and_the_page_no_longer_names_it()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        using (var declare = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team"))
        {
            declare.Content = JsonContent.Create(new { operation = "refunds.create" });
            using var declared = await client.SendAsync(declare, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
        }

        using var request = ContractApiTest.Request(HttpMethod.Delete, Subscriptions + "?operation=refunds.create", "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ContractApiTest.Body(response);
        Assert.Empty(Row(body, "POST /refunds").GetProperty("declared").EnumerateArray());
        Assert.Empty(body.GetProperty("mine").EnumerateArray());
    }

    // Q1: at any time, an API deleted since or made private by its owner included: the entry must not stay behind
    [Fact]
    public async Task A_team_withdraws_its_subscription_to_an_API_that_is_no_longer_there()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Subscribe("checkout-team", "  - api: acme-gone\n    operation: refunds.create\n    declaredAt: 2026-12-09T08:00:00+00:00\n");
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Delete, "/api/portal/apis/acme-gone/subscriptions?operation=refunds.create", "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("acme-gone", await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    // S2_checkout-team, abonnée à refunds.create, reçoit avant la fusion le même avis que l'équipe fidélité
    [Fact]
    public async Task A_team_subscribed_without_traffic_finds_the_notice_of_the_version_proposed()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Subscribe("checkout-team", "  - api: acme-payments\n    operation: refunds.create\n    declaredAt: 2026-12-09T08:00:00+00:00\n");
        using var client = host.CreateClient();

        var notice = Assert.Single((await NoticedAsync(client, "checkout-team")).EnumerateArray());

        Assert.Equal(("acme-payments", "2.4.1", "3.0.0", Opened),
            (notice.GetProperty("api").GetString(), notice.GetProperty("currentVersion").GetString(), notice.GetProperty("proposedVersion").GetString(), notice.GetProperty("noticedAt").GetDateTimeOffset()));
        var operation = Assert.Single(notice.GetProperty("operations").EnumerateArray());
        Assert.Equal(("refunds.create", "checkout-team"), (operation.GetProperty("operation").GetString(), operation.GetProperty("subscribedTeam").GetString()));
        Assert.Empty(operation.GetProperty("services").EnumerateArray());
    }

    // A subscription with a name holding a control character is no subscription
    [Fact]
    public async Task A_subscription_to_an_operation_whose_name_holds_a_control_character_is_refused()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team");
        request.Content = JsonContent.Create(new { operation = "refunds\u0007create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(File.Exists(host.SubscriptionsFile("checkout-team")));
    }

    // Any member declares, for their own team space only: a team space named that the caller does not belong to is refused, nothing written
    [Fact]
    public async Task A_declaration_for_a_team_space_the_caller_does_not_belong_to_is_refused_and_writes_nothing()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team");
        request.Headers.Add("Foundry-Team-Space", "fidelite");
        request.Content = JsonContent.Create(new { operation = "refunds.create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.Forbidden, "NotATeamSpaceMember");
        Assert.False(File.Exists(host.SubscriptionsFile("fidelite")));
        Assert.False(File.Exists(host.SubscriptionsFile("checkout-team")));
    }

    [Fact]
    public async Task A_withdrawal_for_a_team_space_the_caller_does_not_belong_to_is_refused_and_leaves_its_subscriptions_as_they_are()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Subscribe("fidelite", "  - api: 'acme-payments'\n    operation: 'refunds.create'\n    declaredAt: '2026-12-09T08:00:00Z'\n");
        var before = await File.ReadAllTextAsync(host.SubscriptionsFile("fidelite"), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Delete, Subscriptions + "?operation=refunds.create", "checkout-team");
        request.Headers.Add("Foundry-Team-Space", "fidelite");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.Forbidden, "NotATeamSpaceMember");
        Assert.Equal(before, await File.ReadAllTextAsync(host.SubscriptionsFile("fidelite"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_declaration_without_team_space_by_a_member_of_several_is_refused_and_writes_nothing()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team,fidelite");
        request.Content = JsonContent.Create(new { operation = "refunds.create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "TeamSpaceNotChosen");
        Assert.False(File.Exists(host.SubscriptionsFile("fidelite")));
        Assert.False(File.Exists(host.SubscriptionsFile("checkout-team")));
    }

    [Fact]
    public async Task A_team_declaring_its_subscription_leaves_the_subscriptions_of_another_team_untouched()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Subscribe("fidelite", "  - api: 'acme-payments'\n    declaredAt: '2026-12-09T08:00:00Z'\n");
        var before = await File.ReadAllTextAsync(host.SubscriptionsFile("fidelite"), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team");
        request.Content = JsonContent.Create(new { operation = "refunds.create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(before, await File.ReadAllTextAsync(host.SubscriptionsFile("fidelite"), TestContext.Current.CancellationToken));
    }

    // A subscriptions file present that does not read is never overwritten: the change is refused with its reason
    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task A_change_to_a_subscriptions_file_that_does_not_read_is_refused_and_leaves_it_as_it_is(string method)
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Subscribe("checkout-team", "  - [\n");
        var before = await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(new HttpMethod(method), Subscriptions + "?operation=refunds.create", "checkout-team");
        request.Content = method == "POST" ? JsonContent.Create(new { operation = "refunds.create" }) : null;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "TeamFolderUnreadable");
        Assert.Equal(before, await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken));
    }

    // A folder Foundry may only read is no failure of the server: the refusal says what to repair and when to ask again
    [Fact]
    public async Task A_subscription_in_a_team_folder_that_cannot_be_written_is_refused()
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        host.Block("checkout-team");
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Post, Subscriptions, "checkout-team");
        request.Content = JsonContent.Create(new { operation = "refunds.create" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "TeamFolderNotWritable");
        Assert.NotNull(response.Headers.RetryAfter);
    }

    // A4.2: nobody subscribes to an API no team owns, and the refusal leaves the subscriptions as they were
    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task A_change_of_subscription_to_an_API_without_owner_is_refused_and_keeps_nothing(string method)
    {
        using var host = new SubscriptionsHost();
        await host.SeedAsync(ApiOwner.Common(), TestContext.Current.CancellationToken);
        host.Subscribe("checkout-team", "  - api: 'acme-payments'\n    operation: 'refunds.create'\n    declaredAt: '2026-12-09T08:00:00Z'\n");
        var before = await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(new HttpMethod(method), Subscriptions + "?operation=refunds.create", "checkout-team");
        request.Content = method == "POST" ? JsonContent.Create(new { operation = "refunds.get" }) : null;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await response.AssertRefusedAsync(HttpStatusCode.Forbidden, "ApiWithoutOwner");
        Assert.Equal(before, await File.ReadAllTextAsync(host.SubscriptionsFile("checkout-team"), TestContext.Current.CancellationToken));
    }

    private static JsonElement Row(JsonElement subscriptions, string key) =>
        subscriptions.GetProperty("operations").EnumerateArray().Single(row => row.GetProperty("key").GetString() == key);

    /// <summary>The notices of the team space once the projection at start has left one, or as they are after the patience of the test.</summary>
    private static async Task<JsonElement> NoticedAsync(HttpClient client, string team)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Notices, team);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var notices = (await ContractApiTest.Body(response)).GetProperty("notices").Clone();
            if (notices.GetArrayLength() > 0 || DateTimeOffset.UtcNow > deadline)
            {
                return notices;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>The host whose shared directory holds the documents of the last pass and whose team spaces are its own.</summary>
    private sealed class SubscriptionsHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-consumer-subscriptions-");
        private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-consumer-subscriptions-teams-");

        public string SubscriptionsFile(string team) => Path.Combine(teamSpaces.FullName, team, ".foundry", "subscriptions.yaml");

        /// <summary>A file where the <c>.foundry</c> folder of the team should be: nothing is written there.</summary>
        public void Block(string team)
        {
            var folder = Path.Combine(teamSpaces.FullName, team, ".foundry");
            Directory.CreateDirectory(folder);
            Directory.Delete(folder, recursive: true);
            File.WriteAllText(folder, string.Empty);
        }

        public void Subscribe(string team, string entries) => Write(SubscriptionsFile(team), "subscriptions:\n" + entries);

        public Task SeedAsync(CancellationToken cancellationToken) => SeedAsync(ApiOwner.Of([new TeamSpaceId("payments-team")]), cancellationToken);

        public async Task SeedAsync(ApiOwner owner, CancellationToken cancellationToken)
        {
            var api = ApiIdentity.Of("acme-payments", "2.4.1");
            var comparison = new VersionComparison(
                new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
                    new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
                    new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
                new ComparisonOutcome(
                    new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                        new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
                    new ComparisonFindings(ComparisonState.ProposedAt(Opened), ChangedOperations.Of(
                    [
                        new ChangedOperation(new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create")),
                            new OperationChanges([new OperationChange(
                                new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(string.Empty))),
                                new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))])),
                    ]))));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
                [new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)))], []),
                new CataloguePass(Opened, VersionComparisons.Of([comparison]))), cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(api,
                new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, [])]),
                new OperationsTraffic(Opened, [new OperationTraffic("POST /refunds", 3, []) { Consumers = [new ConsumerTraffic("loyalty-service", 3)] }]),
                [], cancellationToken);
            Write(Path.Combine(teamSpaces.FullName, "fidelite", ".foundry", "services.yaml"), "services:\n  - loyalty-service\n");
            Write(Path.Combine(teamSpaces.FullName, "checkout-team", ".foundry", "services.yaml"), "services:\n  - checkout-service\n");
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.team-spaces.directory"] = teamSpaces.FullName,
            ["foundry.microcks.url"] = NothingListening(),
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            foreach (var folder in new[] { decisions, teamSpaces }.Where(folder => disposing && Directory.Exists(folder.FullName)))
            {
                folder.Delete(recursive: true);
            }
        }

        private static void Write(string file, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
        }

        private static string NothingListening()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }
    }
}
