using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// One suite of the notices to the consumers (#560, FR-303), played against each adapter an instance may choose: the files
/// of <c>foundry.decisions.directory</c> and the SQLite database whose schema the chart's schema project gives. Each adapter
/// is built as a start of Foundry builds it, from <c>foundry.storage.mode</c> (<c>AddCatalogueModule</c>); every reading
/// comes from a new start, so that it survives a restart. Linked into Foundry.IntegrationTest, where it plays against
/// PostgreSQL too.
/// </summary>
public abstract class ConsumerNoticesStoresContractTests : IDisposable
{
    protected static readonly TeamSpaceId Checkout = new("checkout-team");
    private static readonly TeamSpaceId Billing = new("billing-team");
    private static readonly DateTimeOffset ProposedAt = new(2026, 12, 9, 11, 5, 0, TimeSpan.Zero);

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-consumer-notices-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    [Fact]
    public async Task Before_the_first_notice_a_team_space_has_none()
    {
        Assert.Empty(await Start().NoticesOfAsync(Checkout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_notices_are_read_whole_by_a_new_start_in_the_order_kept_and_by_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().AddAsync(Checkout, Notice(42, ProposedAt, ("refunds.create", "POST /refunds", ["checkout-service"])), token);
        await Start().AddAsync(Billing, Notice(42, ProposedAt, ("refunds.create", "POST /refunds", ["billing-service"])), token);
        await Start().AddAsync(Checkout, Notice(43, ProposedAt.AddHours(2),
            ("refunds.create", "POST /refunds", ["checkout-service"]), ("payments.capture", "POST /payments/{id}/capture", ["checkout-service", "checkout-batch"])), token);

        Assert.Equal(
            [
                "acme-payments acme/payments-contracts#42 2.4.1→3.0.0 2026-12-09T11:05:00.0000000+00:00 refunds.create(POST /refunds)=checkout-service",
                "acme-payments acme/payments-contracts#43 2.4.1→3.0.0 2026-12-09T13:05:00.0000000+00:00 refunds.create(POST /refunds)=checkout-service"
                    + " payments.capture(POST /payments/{id}/capture)=checkout-service,checkout-batch",
            ],
            Texts(await Start().NoticesOfAsync(Checkout, token)));
        Assert.Equal(
            ["acme-payments acme/payments-contracts#42 2.4.1→3.0.0 2026-12-09T11:05:00.0000000+00:00 refunds.create(POST /refunds)=billing-service"],
            Texts(await Start().NoticesOfAsync(Billing, token)));
        Assert.Empty(await Start().NoticesOfAsync(new TeamSpaceId("orders-team"), token));
    }

    [Fact]
    public async Task A_notice_read_again_is_the_one_kept_so_that_the_same_one_is_not_kept_twice()
    {
        var token = TestContext.Current.CancellationToken;
        var notice = Notice(42, ProposedAt, ("refunds.create", "POST /refunds", ["checkout-service"]));
        await Start().AddAsync(Checkout, notice, token);

        Assert.True((await Start().NoticesOfAsync(Checkout, token)).HasNoticed(notice));
    }

    [Fact]
    public async Task An_operation_the_team_is_subscribed_to_is_read_again_as_subscribed_by_that_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        var noticed = new NoticedOperation(new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create")),
            new NoticedConsumers(CallingServices.None, [Checkout]));
        await Start().AddAsync(Checkout, new ConsumerNotice(Notice(42, ProposedAt).Heading, NoticedOperations.Of([noticed])), token);

        var read = Assert.Single(Assert.Single(await Start().NoticesOfAsync(Checkout, token)).Operations);

        Assert.True(read.IsSubscribedOnly());
        Assert.Equal([Checkout], read.Subscribers);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>The store of the notices of one start of Foundry in this suite's mode.</summary>
    protected IConsumerNoticesGateway Start()
    {
        var settings = Settings();
        settings["foundry:team-spaces:directory"] = Path.Combine(Folder, "team-spaces");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddCatalogueModule(configuration).BuildServiceProvider().GetRequiredService<IConsumerNoticesGateway>();
    }

    /// <summary>The notice of the pull request of this number that proposes acme-payments v3.0.0 over v2.4.1, naming these operations.</summary>
    protected static ConsumerNotice Notice(int pullRequest, DateTimeOffset at, params (string Id, string Key, string[] Services)[] operations) => new(
        new NoticeHeading(
            new NoticedVersion(
                new VersionProposal(new ApiName("acme-payments"),
                    new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(pullRequest))),
                new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0"))),
            at),
        NoticedOperations.Of(operations.Select(operation => new NoticedOperation(
            new OperationName(new OperationKey(operation.Key), new OperationId(operation.Id)),
            CallingServices.Of(operation.Services.Select(service => new ServiceName(service)))))));

    /// <summary>What each notice names, in the order read.</summary>
    private static List<string> Texts(TeamNotices notices) => [.. notices.Select(notice =>
        string.Join(' ',
            notice.Heading.Version.Proposal.Api.Value,
            notice.Heading.Version.Proposal.PullRequest.Repository.Value + "#" + notice.Heading.Version.Proposal.PullRequest.Number.Value,
            notice.Heading.Version.Versions.Current.Value + "→" + notice.Heading.Version.Versions.Proposed.Value,
            notice.Heading.NoticedAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            string.Join(' ', notice.Operations.Select(operation =>
                operation.Operation.Identifier!.Text + "(" + operation.Operation.Key.Value + ")=" + string.Join(',', operation.Services.Select(service => service.Text))))))];
}
