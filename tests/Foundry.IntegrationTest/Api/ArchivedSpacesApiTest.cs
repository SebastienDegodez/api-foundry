using System.Net;
using Foundry.Application.Access;
using Foundry.Application.Proposal;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The archiving of the team spaces through the HTTP API (A2.2), in files and in SQLite: what it closes, who decides it, on which replica it
/// holds, what a personal token of the space still opens, which of its pull requests are followed, and what is answered while nobody can tell
/// which spaces are archived.
/// </summary>
public sealed class ArchivedSpacesApiTest : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-archived-spaces-");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_space_that_owns_no_API_is_archived_then_restored_as_it_was(string storage)
    {
        await using var replica = Replica(storage);

        await replica.ArchiveThenRestoreAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_archived_space_validates_no_claim_and_makes_none_until_it_is_restored(string storage)
    {
        await using var replica = Replica(storage);

        await replica.CountNoArchivedSpaceAsAnotherTeamAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_archiving_made_on_a_replica_holds_on_the_other_and_after_a_restart(string storage)
    {
        await using (var first = Replica(storage))
        {
            await using var second = Replica(storage);
            await first.SeedClaimsAsync();
            Assert.Contains(ArchivesReplica.Archived, await second.SpacesOfAsync("claire"), StringComparison.Ordinal);
            await first.ArchiveAsync();
            Assert.Equal("[]", await second.SpacesOfAsync("claire"));
        }

        await using var restarted = Replica(storage);

        Assert.Equal("[]", await restarted.SpacesOfAsync("claire"));
    }

    // AC-04: the group of Inès administers paiements, and nothing else.
    [Fact]
    public async Task Who_does_not_administer_the_instance_neither_archives_nor_restores_nor_reads_the_list()
    {
        await using var replica = Replica("file");
        await replica.SeedClaimsAsync();
        await replica.GiveInesAsync();

        var refused = new[]
        {
            await replica.SendAsync(HttpMethod.Post, ArchivesReplica.Route, "GRP-INES", new { space = ArchivesReplica.Archived }),
            await replica.SendAsync(HttpMethod.Delete, ArchivesReplica.Route + "?space=paiements", "GRP-INES"),
            await replica.SendAsync(HttpMethod.Get, ArchivesReplica.Route, "GRP-INES"),
            await replica.ArchiveAsync("claire", "Not A Space"),
        };

        Assert.All(refused, answer => Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (answer.Status, Proposals.Refusal(answer.Body))));
        Assert.Contains(ArchivesReplica.Archived, await replica.SpacesOfAsync("claire"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_names_no_space_is_refused()
    {
        await using var replica = Replica("file");

        var (unreadable, typed) = await replica.ArchiveAsync(space: "Not A Space");
        var (none, missing) = await replica.ArchiveAsync(space: null);
        var (unknown, ghost) = await replica.ArchiveAsync(space: "fantome");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SpaceIdentifierUnreadable"), (unreadable, Proposals.Refusal(typed)));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SpaceIdentifierUnreadable"), (none, Proposals.Refusal(missing)));
        Assert.Equal((HttpStatusCode.NotFound, "SpaceUnknown"), (unknown, Proposals.Refusal(ghost)));
    }

    // An archived space could be missing from what is read: nobody enters any space, and nothing is decided.
    [Fact]
    public async Task While_the_journal_cannot_be_read_no_space_opens_and_nothing_is_decided()
    {
        await using var replica = Replica("file");
        await replica.SeedClaimsAsync();
        await replica.ArchiveAsync();
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "file", "decisions", ".access", "space-archives.jsonl"), "{ torn\n", TestContext.Current.CancellationToken);

        var answers = new[]
        {
            await replica.AsAsync("paul", HttpMethod.Get, "/api/my-team-spaces"),
            await replica.AsAsync("nadia", HttpMethod.Get, "/api/admin/team-spaces"),
            await replica.AsAsync("nadia", HttpMethod.Get, ArchivesReplica.Route),
            await replica.ReopenAsync(),
        };

        Assert.All(answers, answer => Assert.Equal((HttpStatusCode.ServiceUnavailable, "ArchivedSpacesUnreadable"), (answer.Status, Proposals.Refusal(answer.Body))));
    }

    // Two ways to give a right in the space: by a role, and by the group that bears its name.
    [Theory]
    [InlineData("checkout")]
    [InlineData("paiements")]
    public async Task A_personal_token_of_an_archived_space_opens_nothing_and_no_pull_request_until_it_is_restored(string space)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
        await using var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.CreateSubdirectory("tokens").FullName, "file"), clock);
        await host.GiveAsync(SpaceRole.Contributor);
        var token = await host.CreateAsync("proposal", space: space);
        var journal = host.Services.GetRequiredService<ISpaceArchiveJournalGateway>();
        var by = new RoleTrace("Nadia", clock.GetUtcNow());

        var before = await host.WithAsync(token, HttpMethod.Get, "/api/portal/catalogue");
        await journal.ArchiveAsync(new RoleDecisionId(Guid.NewGuid()), (held, _) => held.Archive(new TeamSpaceId(space), new ApisToTransfer([], 0), by), Token);
        var read = await host.WithAsync(token, HttpMethod.Get, "/api/portal/catalogue");
        var proposed = await host.WithAsync(token, HttpMethod.Post, "/api/proposals/p-1/pull-request");
        await journal.RestoreAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Restore(new TeamSpaceId(space), by), Token);
        var after = await host.WithAsync(token, HttpMethod.Get, "/api/portal/catalogue");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (before.Status, after.Status));
        Assert.All([read, proposed], answer => Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRefused"), (answer.Status, Proposals.Refusal(answer.Body))));
        Assert.Equal(0, host.Forge.Opened);
    }

    [Fact]
    public async Task The_pull_requests_of_an_archived_space_are_followed_again_once_it_is_restored()
    {
        await using var host = new FollowingHost(Settings("file"));
        var deliveries = host.Services.GetRequiredService<IDeliveredExamplesJournalGateway>();
        var journal = host.Services.GetRequiredService<ISpaceArchiveJournalGateway>();
        var (space, by) = (new TeamSpaceId("livraison"), new RoleTrace("Nadia", DateTimeOffset.UnixEpoch));
        await deliveries.RecordAsync(space, OpenedExample, Token);
        await journal.ArchiveAsync(new RoleDecisionId(Guid.NewGuid()), (held, _) => held.Archive(space, new ApisToTransfer([], 0), by), Token);

        await host.FollowAsync();
        var whileArchived = host.Asked;
        await journal.RestoreAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Restore(space, by), Token);
        await host.FollowAsync();

        Assert.Equal((0, 1), (whileArchived, host.Asked));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ExamplePullRequestOpened OpenedExample => new(
        new DeliveredExample(new ExampleSubject(ApiIdentity.Of("api-colis", "1.4.0"), new ReviewItemKey(new OperationKey("GET /colis"), new ItemName("colis"))),
            new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer("Karim"))),
        new PullRequestOpening(new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "acme/livraison-api", "main"), new BranchName("foundry/7")),
            new Uri("https://github.example/acme/livraison-api/pull/7"), new PullRequestPin("7", new MergeCommit("c0ffee7"))), DateTimeOffset.UnixEpoch));

    private Dictionary<string, string> Settings(string storage) => new(PersonalTokenHost.StorageIn(folder.CreateSubdirectory(storage).FullName, storage))
    {
        ["foundry.team-spaces.directory"] = folder.CreateSubdirectory("spaces").FullName,
    };

    private AssignmentsReplica Replica(string storage) => new(Path.Combine(folder.FullName, storage, "decisions"), Settings(storage));

    /// <summary>A host whose forge counts the pull requests it is asked about, its rounds of follow-up run by the test.</summary>
    private sealed class FollowingHost(Dictionary<string, string> settings) : FoundryHost, IPullRequestMergesGateway
    {
        public int Asked { get; private set; }

        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>(settings) { ["foundry.proposals.follow-up-interval"] = "PT0S" };

        public Task FollowAsync() => Services.GetRequiredService<FollowOpenedPullRequestsUseCase>().HandleAsync(new FollowOpenedPullRequestsCommand(PassId.New()), Token);

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken)
        {
            Asked++;
            return ValueTask.FromException<ForgePullRequestStatus>(new HttpRequestException("the forge does not answer"));
        }

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IPullRequestMergesGateway>(this)));
        }
    }
}
