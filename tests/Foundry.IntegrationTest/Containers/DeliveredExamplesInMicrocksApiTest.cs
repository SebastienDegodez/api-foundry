using System.Net;
using System.Text.Json;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.IntegrationTest.Api;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The delivered examples of a team space, read in Microcks by the projector (FR-104, EP-001-S12), through the .NET host:
/// the journal of payments-team holds « remboursement-nominal » of acme-refunds 2.3.0, which the shared Microcks imported
/// and a team's CI tested against Microcks' own mocks; the projection at start reads Microcks with the read-only service
/// account, and <c>GET /api/delivered-examples</c> serves the entry imported, with its last test, passed, dated.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class DeliveredExamplesInMicrocksApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string TeamSpace = "payments-team";
    private const string Operation = "POST /refunds";
    private const string Example = "remboursement-nominal";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Inès voit « remboursement-nominal » importé dans Microcks et son dernier test réussi, daté
    [Fact]
    public async Task S1_Walking_skeleton_the_team_space_shows_the_delivered_example_imported_with_its_last_test_passed()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        MicrocksExamplesTests.ImportAcmeRefunds(infrastructure);
        var passed = await new MicrocksLaunchedTests(microcks)
            .LaunchAsync("acme-refunds:2.3.0", MicrocksLaunchedTests.ItsOwnMocks + "acme-refunds/2.3.0", [Operation], cancellation);
        using var host = new ReadingHost(microcks.ToString().TrimEnd('/'));
        await host.Journal();
        using var client = host.CreateClient();

        var (status, entry) = await EntryOnceRead(client, cancellation);

        Assert.Equal(HttpStatusCode.OK, status);
        var read = entry.GetProperty("microcks");
        Assert.True(read.ValueKind == JsonValueKind.Object, "the projector read nothing in Microcks for the example: " + entry);
        Assert.Equal("imported", read.GetProperty("import").GetString());
        Assert.Equal("passed", read.GetProperty("lastTest").GetProperty("outcome").GetString());
        Assert.Equal(passed, read.GetProperty("lastTest").GetProperty("at").GetDateTimeOffset());
    }

    /// <summary>The entry of the example as the host serves it, once a pass of the projector has read Microcks for it, or as it is after the patience.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Entry)> EntryOnceRead(HttpClient client, CancellationToken cancellation)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            var (status, body) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/delivered-examples", TeamSpace));
            var entry = status == HttpStatusCode.OK ? body.GetProperty("entries").EnumerateArray().FirstOrDefault() : default;
            var read = entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty("microcks", out var microcks) && microcks.ValueKind == JsonValueKind.Object;
            if (read || DateTimeOffset.UtcNow > deadline)
            {
                return (status, entry);
            }

            await Task.Delay(200, cancellation);
        }
    }

    /// <summary>The host on the shared Microcks, its projection at start, its journals in a folder of its own.</summary>
    private sealed class ReadingHost(string url) : FoundryHost
    {
        private readonly string decisions = Directory.CreateTempSubdirectory("foundry-microcks-reading-").FullName;

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
        };

        /// <summary>The journal of payments-team holds « remboursement-nominal » of acme-refunds 2.3.0, its pull request merged.</summary>
        public async Task Journal()
        {
            var journal = new FileDeliveredExamplesJournal(decisions);
            var address = new Uri("https://github.com/paiements/acme-refunds/pull/212");
            await journal.RecordAsync(new TeamSpaceId(TeamSpace), new ExamplePullRequestOpened(
                new DeliveredExample(
                    new ExampleSubject(ApiIdentity.Of("acme-refunds", "2.3.0"), new ReviewItemKey(new OperationKey(Operation), new ItemName(Example))),
                    new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer("Inès"))),
                new PullRequestOpening(new PullRequestLocation(
                    new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-refunds", "main"), new BranchName("foundry/acme-refunds-212")),
                    address, new PullRequestPin("212", new MergeCommit("c0ffee212"))), DateTimeOffset.UtcNow)), TestContext.Current.CancellationToken);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions))
            {
                Directory.Delete(decisions, recursive: true);
            }
        }
    }
}
