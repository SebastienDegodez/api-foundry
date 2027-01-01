using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ContractChange = Foundry.Domain.Proposal.ContractChange;
using PullRequestState = Foundry.Domain.Proposal.PullRequestState;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// One suite of the stores of <c>StoresModule</c>, played against each adapter an instance may choose (#617, AC-04): the
/// files of <c>foundry.decisions.directory</c> and the SQLite database whose schema the chart's schema project gives. Each
/// adapter is built as a start of Foundry builds it, from <c>foundry.storage.mode</c> (<c>AddStoresModule</c>); every
/// reading comes from a new start, so that it survives a restart. Linked into Foundry.IntegrationTest, where it plays
/// against PostgreSQL too (#618, AC-05).
/// </summary>
public abstract class StoresContractTests : IDisposable
{
    protected static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2027-01-06T12:00:00Z", CultureInfo.InvariantCulture);
    protected static readonly TeamSpaceId Payments = new("payments-team");
    protected static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly RepositoryName Former = new(Forge.GitHub, "paiements/order-api");
    private static readonly RepositoryName Declared = new(Forge.GitHub, "paiements/acme-payments");

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-stores-").FullName;

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    [Fact]
    public async Task Contract_changes_are_read_in_the_order_they_were_kept_by_their_team_space_only()
    {
        var stores = Start();
        var correction = Change(ContractChange.Correction, "482", Noon);
        var update = Change(ContractChange.Update, "497", Noon.AddMinutes(-5));
        await stores.ContractChanges.RecordAsync(Payments, correction, TestContext.Current.CancellationToken);
        await stores.ContractChanges.RecordAsync(Claims, Change(ContractChange.Update, "12", Noon), TestContext.Current.CancellationToken);
        await stores.ContractChanges.RecordAsync(Payments, update, TestContext.Current.CancellationToken);

        Assert.Equal([correction, update], await Start().ContractChanges.DeliveriesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Start().ContractChanges.DeliveriesAsync(new TeamSpaceId("orders-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Contract_changes_are_kept_and_read_asynchronously_in_the_order_they_were_kept_by_their_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        Assert.Empty(await stores.ContractChanges.DeliveriesAsync(Payments, token));
        var correction = Change(ContractChange.Correction, "482", Noon);
        var update = Change(ContractChange.Update, "497", Noon.AddMinutes(-5));
        await stores.ContractChanges.RecordAsync(Payments, correction, token);
        await stores.ContractChanges.RecordAsync(Claims, Change(ContractChange.Update, "12", Noon), token);
        await stores.ContractChanges.RecordAsync(Payments, update, token);

        Assert.Equal([correction, update], await Start().ContractChanges.DeliveriesAsync(Payments, token));
        Assert.Empty(await Start().ContractChanges.DeliveriesAsync(new TeamSpaceId("orders-team"), token));
    }

    [Fact]
    public async Task Delivered_examples_are_kept_and_settled_asynchronously_one_settlement_per_pull_request_by_team_space()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        Assert.Empty(await stores.DeliveredExamples.TeamSpacesAsync(token));
        var first = Opened("remboursement-partiel-25-eur", "482", Noon);
        var second = Opened("refus-devise-inconnue", "497", Noon);
        await stores.DeliveredExamples.RecordAsync(Payments, first, token);
        await stores.DeliveredExamples.RecordAsync(Payments, second, token);
        await stores.DeliveredExamples.RecordAsync(Claims, Opened("sinistre-declare", "12", Noon), token);

        Assert.True(await stores.DeliveredExamples.SettleAsync(Payments, Settled("497", PullRequestState.Merged, Noon.AddHours(1)), token));
        Assert.False(await Start().DeliveredExamples.SettleAsync(Payments, Settled("497", PullRequestState.Closed, Noon.AddHours(2)), token));
        Assert.True(await stores.DeliveredExamples.SettleAsync(Claims, Settled("497", PullRequestState.Closed, Noon.AddHours(2)), token));

        Assert.Equal([new ExampleDelivery(first, PullRequestState.Opened), new ExampleDelivery(second, PullRequestState.Merged)],
            (await Start().DeliveredExamples.JournalAsync(Payments, token)).Entries());
        Assert.Equal([Claims, Payments], await Start().DeliveredExamples.TeamSpacesAsync(token));
    }

    // Two openings at the same time: the entries keep the order the journal kept them in.
    [Fact]
    public async Task Delivered_examples_keep_their_openings_and_one_settlement_per_pull_request_by_team_space()
    {
        var stores = Start();
        var first = Opened("remboursement-partiel-25-eur", "482", Noon);
        var second = Opened("refus-devise-inconnue", "497", Noon);
        await stores.DeliveredExamples.RecordAsync(Payments, first, TestContext.Current.CancellationToken);
        await stores.DeliveredExamples.RecordAsync(Payments, second, TestContext.Current.CancellationToken);
        await stores.DeliveredExamples.RecordAsync(Claims, Opened("sinistre-declare", "12", Noon), TestContext.Current.CancellationToken);
        var merged = Settled("497", PullRequestState.Merged, Noon.AddHours(1));

        Assert.True(await stores.DeliveredExamples.SettleAsync(Payments, merged, TestContext.Current.CancellationToken));
        Assert.False(await Start().DeliveredExamples.SettleAsync(Payments, Settled("497", PullRequestState.Closed, Noon.AddHours(2)), TestContext.Current.CancellationToken));
        Assert.True(await stores.DeliveredExamples.SettleAsync(Claims, Settled("497", PullRequestState.Closed, Noon.AddHours(2)), TestContext.Current.CancellationToken));

        Assert.Equal([new ExampleDelivery(first, PullRequestState.Opened), new ExampleDelivery(second, PullRequestState.Merged)],
            (await Start().DeliveredExamples.JournalAsync(Payments, TestContext.Current.CancellationToken)).Entries());
        Assert.Equal([Claims, Payments], await Start().DeliveredExamples.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_pull_request_is_found_by_its_address_in_the_team_space_that_opened_it_only()
    {
        var token = TestContext.Current.CancellationToken;
        var delivered = Pulled(new PullRequestOrigin(PullRequestKind.Proposal, new ApiName("acme-payments")), "482");
        var folder = Pulled(new PullRequestOrigin(PullRequestKind.TeamSettings, null), "497");
        var of = (string number) => PullRequestId.Of(new Uri(Address(number)));
        Assert.Null(await Start().OpenedPullRequests.FindAsync(Payments, of("482"), token));

        await Start().OpenedPullRequests.RememberAsync(Payments, delivered, token);
        await Start().OpenedPullRequests.RememberAsync(Payments, folder, token);

        Assert.Equal(delivered, await Start().OpenedPullRequests.FindAsync(Payments, of("482"), token));
        Assert.Equal(folder, await Start().OpenedPullRequests.FindAsync(Payments, of("497"), token));
        Assert.Null(await Start().OpenedPullRequests.FindAsync(Payments, of("498"), token));
        Assert.Null(await Start().OpenedPullRequests.FindAsync(Claims, of("482"), token));
    }

    // The same change asked again gives the pull request the forge already opened.
    [Fact]
    public async Task A_pull_request_opened_again_is_remembered_as_last_opened()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().OpenedPullRequests.RememberAsync(Payments, Pulled(new PullRequestOrigin(PullRequestKind.TeamSettings, null), "482"), token);

        await Start().OpenedPullRequests.RememberAsync(Payments, Pulled(new PullRequestOrigin(PullRequestKind.TeamSettings, null), "482", "b2c3d4e"), token);

        Assert.Equal(Pulled(new PullRequestOrigin(PullRequestKind.TeamSettings, null), "482", "b2c3d4e"), await Start().OpenedPullRequests.FindAsync(Payments, PullRequestId.Of(new Uri(Address("482"))), token));
    }

    [Fact]
    public async Task The_last_reading_of_Microcks_replaces_the_former_one_of_its_team_space_only()
    {
        var stores = Start();
        Assert.Null(await stores.MicrocksReadings.ReadAsync(Payments, TestContext.Current.CancellationToken));
        await stores.MicrocksReadings.WriteAsync(Payments, Reading(Noon, MicrocksImport.NotImported, null), TestContext.Current.CancellationToken);
        await stores.MicrocksReadings.WriteAsync(Claims, Reading(Noon, MicrocksImport.Imported, null), TestContext.Current.CancellationToken);

        await stores.MicrocksReadings.WriteAsync(Payments, Reading(Noon.AddMinutes(10), MicrocksImport.NotYetInLaterVersion, new LastTest(TestOutcome.Failed, Noon)), TestContext.Current.CancellationToken);

        var read = (await Start().MicrocksReadings.ReadAsync(Payments, TestContext.Current.CancellationToken))!;
        Assert.Equal(Noon.AddMinutes(10), read.ReadAt);
        Assert.Equal(Reading(Noon.AddMinutes(10), MicrocksImport.NotYetInLaterVersion, new LastTest(TestOutcome.Failed, Noon)).Examples, read.Examples);
        Assert.Equal(MicrocksImport.Imported, Assert.Single((await Start().MicrocksReadings.ReadAsync(Claims, TestContext.Current.CancellationToken))!.Examples).State.Import.Kind);
    }

    [Fact]
    public async Task Path_decisions_are_read_in_the_order_they_were_kept_by_their_team_space_only()
    {
        var stores = Start();
        var confirmed = Decided(new PathConfirmation(Pattern("/payments/{paymentId}")), "Inès", Noon);
        var corrected = Decided(new PathCorrection(Pattern("/refunds/{id}"), Pattern("/refunds/{refundId}")), "Malik", Noon.AddMinutes(5));
        await stores.PathDecisions.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);
        await stores.PathDecisions.RecordAsync(Claims, Decided(new PathConfirmation(Pattern("/claims/{claimId}")), "Inès", Noon), TestContext.Current.CancellationToken);
        await stores.PathDecisions.RecordAsync(Payments, corrected, TestContext.Current.CancellationToken);

        var read = await Start().PathDecisions.DecisionsAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([(confirmed.Stamp, "/payments/{paymentId}"), (corrected.Stamp, "/refunds/{id} /refunds/{refundId}")],
            read.Select(decided => (decided.Stamp, Text(decided.Decision))));
    }

    [Fact]
    public async Task Audits_are_replaced_by_source_and_keep_the_repository_until_git_answers_again()
    {
        var stores = Start();
        await stores.Audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);
        await stores.Audits.ReplaceAsync(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, "Order API-1.0.yaml")], TestContext.Current.CancellationToken);
        await stores.Audits.ReplaceAsync(Claims, SourceKind.File, null, [Audited(SourceKind.File, "claims.yaml")], TestContext.Current.CancellationToken);

        Assert.Equal(Former, (await Start().Audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).ReadFrom);
        Assert.Equal(["git:order.yaml", "microcks:Order API-1.0.yaml"], await KeysAsync(Payments));

        var payment = Audited(SourceKind.Git, "acme-payments.yaml");
        await Start().Audits.ReplaceAsync(Payments, SourceKind.Git, Declared, [payment], TestContext.Current.CancellationToken);

        var kept = await Start().Audits.KeptAsync(Payments, TestContext.Current.CancellationToken);
        Assert.Equal(Declared, kept.ReadFrom);
        Assert.Equal(["microcks:Order API-1.0.yaml", "git:acme-payments.yaml"], await KeysAsync(Payments));
        Assert.Equal(payment, kept.Audits[^1]);
        Assert.Equal(["file:claims.yaml"], await KeysAsync(Claims));
        Assert.Equal(new AuditsKept([], null), await Start().Audits.KeptAsync(new TeamSpaceId("orders-team"), TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>The stores of one start of Foundry in this suite's mode.</summary>
    private Stores Start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        var provider = new ServiceCollection().AddStoresModule(configuration).BuildServiceProvider();
        return new Stores(provider.GetRequiredService<IContractChangeJournalGateway>(), provider.GetRequiredService<IDeliveredExamplesJournalGateway>(),
            provider.GetRequiredService<IMicrocksReadingStoreGateway>(), provider.GetRequiredService<IPathDecisionJournalGateway>(),
            provider.GetRequiredService<IContractAuditsGateway>(), provider.GetRequiredService<IOpenedPullRequestsGateway>());
    }

    private async Task<List<string>> KeysAsync(TeamSpaceId teamSpace) =>
        [.. (await Start().Audits.KeptAsync(teamSpace, TestContext.Current.CancellationToken)).Audits.Select(audit => audit.Key())];

    private static ContractChangeDelivered Change(ContractChange change, string number, DateTimeOffset at) =>
        new(new ChangedContract(change, new DocumentPath("apis/acme-payments.yaml")),
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(Address(number)), new DecisionStamp(new Reviewer("Inès"), at)));

    private static ExampleSubject Subject(string example) =>
        new(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName(example)));

    protected static ExamplePullRequestOpened Opened(string example, string number, DateTimeOffset at) => new(
        new DeliveredExample(Subject(example),
            new ExampleReview(new ExampleProduction("traffic", new ValueOrigins(new[] { OriginKind.Traffic, OriginKind.Dictionary }.ToValueList())), new Reviewer("Inès"))),
        new PullRequestOpening(
            new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"), new BranchName("foundry/examples")),
                new Uri(Address(number)), new PullRequestPin(number, new MergeCommit("4f2a9c1"))),
            at));

    protected static PullRequestSettled Settled(string number, PullRequestState state, DateTimeOffset at) =>
        new(new PullRequestAddress(Address(number)), new PullRequestSettlement(state, at));

    private static TeamPullRequest Pulled(PullRequestOrigin origin, string number, string commit = "4f2a9c1") => new(origin,
        new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/acme-payments", "main"), new BranchName("foundry/change-" + number)),
            new Uri(Address(number)), new PullRequestPin(number, new MergeCommit(commit))));

    private static string Address(string number) => "https://github.com/paiements/acme-payments/pull/" + number;

    private static MicrocksReading Reading(DateTimeOffset at, MicrocksImport import, LastTest? test) => new(at,
        [new ExampleReading(Subject("remboursement-partiel-25-eur"), new ExampleInMicrocks(
            new ImportState(import, import == MicrocksImport.NotYetInLaterVersion ? new ApiVersion("2.4.0") : null), test))]);

    private static PathPatternDecided Decided(IPathDecision decision, string decider, DateTimeOffset at) =>
        new(decision, new PathDecisionStamp(new Decider(decider), at));

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, NamingOrigin.Person());

    private static string Text(IPathDecision decision) => decision switch
    {
        PathConfirmation confirmation => confirmation.Pattern.Text(),
        PathCorrection correction => correction.Proposed.Text() + " " + correction.Corrected.Text(),
        _ => decision.ToString()!,
    };

    protected static ContractAudited Audited(SourceKind source, string artifact)
    {
        var outline = new YamlContractOutlines().Outline("openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: '2.3.0'\npaths:\n  /payments:\n"
            + "    post:\n      responses:\n        '201':\n          description: Created\n");
        return new ContractAudited(
            new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(source, artifact)), Ruleset.Foundry().Audit(outline)),
            DateTimeOffset.Parse("2027-01-06T10:00:00.123Z", CultureInfo.InvariantCulture));
    }

    private sealed record Stores(
        IContractChangeJournalGateway ContractChanges,
        IDeliveredExamplesJournalGateway DeliveredExamples,
        IMicrocksReadingStoreGateway MicrocksReadings,
        IPathDecisionJournalGateway PathDecisions,
        IContractAuditsGateway Audits,
        IOpenedPullRequestsGateway OpenedPullRequests);
}
