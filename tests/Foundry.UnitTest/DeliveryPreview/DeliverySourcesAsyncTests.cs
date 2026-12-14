using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// The async twins of the delivery sources: the writer and the description read the language of the team space awaited,
/// and say what the synchronous members say; the checks answer the report of the synchronous check.
/// </summary>
public sealed class DeliverySourcesAsyncTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Theory]
    [InlineData(true, "Exemples pour API Pastry 2.0")]
    [InlineData(false, "Examples for API Pastry 2.0")]
    public async Task TheWriterOfTheTwinWritesTheGeneratedTextInTheLanguageOfTheTeamSpace(bool french, string title)
    {
        var sources = DeliveryGates.Sources(DeliveryGates.KeepFiles, french ? Language.French : Language.English, new ScriptedDeliveryChecks());
        var proposal = Submitted();

        var writer = await sources.WriterAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(sources.Writer(Payments).Write(proposal), writer.Write(proposal));
        Assert.Equal(title, writer.Write(proposal).Title.Value);
    }

    [Fact]
    public async Task TheDescriptionOfTheTwinIsTheOneOfTheSynchronousMember()
    {
        var sources = DeliveryGates.Sources(DeliveryGates.KeepFiles, Language.French, new ScriptedDeliveryChecks());
        var proposal = Submitted();

        var described = await sources.DescribeAsync(proposal, Payments, TestContext.Current.CancellationToken);

        Assert.Equal(sources.Describe(proposal, Payments), described);
        Assert.Equal(Language.French, described.Language);
    }

    [Fact]
    public async Task TheSourcesCheckACandidateWithTheChecksTheyAreGiven()
    {
        var scripted = new ScriptedDeliveryChecks();
        scripted.Finds(DeliveryCheck.OpenapiValid, new CheckFinding(FindingReason.SchemaViolation, "api.yaml", "unreadable"));
        var sources = DeliveryGates.Sources(DeliveryGates.KeepFiles, scripted);
        var candidate = Candidate();

        var report = await sources.CheckAsync(candidate, TestContext.Current.CancellationToken);

        Assert.False(report.Deliverable());
        Assert.Equal(scripted.Check(candidate).Failed().Select(result => result.Check), report.Failed().Select(result => result.Check));
    }

    [Fact]
    public async Task TheChecksOfTheTwinsAnswerTheReportsOfTheSynchronousChecks()
    {
        var token = TestContext.Current.CancellationToken;
#pragma warning disable CA1859 // the default twins are only reachable through the interface
        IAsyncDeliveryChecks checks = new Checks(candidate => Report(candidate));
#pragma warning restore CA1859
        DeliveryCandidate first = Candidate();
        DeliveryCandidate second = Candidate();

        var report = await checks.CheckAsync(first, token);
        var reports = await checks.CheckEachAsync([first, second], token);

        Assert.Equal(checks.Check(first).Results(), report.Results());
        Assert.Equal(2, reports.Count);
        Assert.All(reports, each => Assert.True(each.Deliverable()));
        Assert.Empty(await checks.CheckEachAsync([], token));
    }

    [Fact]
    public async Task TheChecksOfTheTwinsStopWhenTheCallerCancelled()
    {
#pragma warning disable CA1859 // the default twins are only reachable through the interface
        IAsyncDeliveryChecks checks = new Checks(candidate => Report(candidate));
#pragma warning restore CA1859
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => checks.CheckAsync(Candidate(), cancelled.Token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(() => checks.CheckEachAsync([Candidate()], cancelled.Token).AsTask());
    }

    [Fact]
    public async Task AnApprovedProposalLeavesForItsPullRequestWithoutTheLanguageWhenTheLanguageCannotBeRead()
    {
        var proposals = await Accepted();
        var token = TestContext.Current.CancellationToken;
        await new ApproveProposalUseCase(proposals, proposals, Sources(new SameLanguageGateway())).HandleAsync(new ApproveProposalCommand(Id, Payments), token);
        var unreadable = Sources(new UnreadableLanguages(new IOException("config.yaml is not YAML")));
        var approved = (await proposals.FindAsync(Id, Payments, token))!;

        var snapshot = approved.ApprovedForDelivery(unreadable.Filter, await unreadable.WriterAsync(Payments, token), unreadable.Checks);

        Assert.Equal("Examples for API Pastry 2.0", snapshot.Content.Description.Title.Value);
    }

    [Fact]
    public async Task AProposalWhoseTextAPersonEditedNeedsNoLanguageToBeApprovedExportedOrChecked()
    {
        var proposals = await Accepted();
        var token = TestContext.Current.CancellationToken;
        new EditPullRequestDescriptionUseCase(proposals, proposals).Handle(new EditPullRequestDescriptionCommand(Id, Payments, "Mine", "Written by a person"));
        var unreadable = Sources(new UnreadableLanguages(new IOException("config.yaml is not YAML")));

        var verdict = await new CheckDeliveryUseCase(proposals, unreadable).HandleAsync(new CheckDeliveryQuery(Id.Value, Payments), token);
        var exported = await new ExportDeliveryUseCase(proposals, unreadable, new EmptyArchive()).HandleAsync(new ExportDeliveryQuery(Id, Payments), token);
        await new ApproveProposalUseCase(proposals, proposals, unreadable).HandleAsync(new ApproveProposalCommand(Id, Payments), token);

        Assert.True(verdict.Deliverable);
        Assert.NotEmpty(exported.Archive());
        Assert.Equal("Mine", (await proposals.FindAsync(Id, Payments, token))!.ApprovedSnapshot().Content.Description.Title.Value);
    }

    [Fact]
    public async Task AProposalThatNeedsTheGeneratedTextSurfacesTheLanguageFailureWhenTheTextIsWritten()
    {
        var proposals = await Accepted();
        var failure = new IOException("config.yaml is not UTF-8");
        var unreadable = Sources(new UnreadableLanguages(failure));
        var token = TestContext.Current.CancellationToken;

        var writer = await unreadable.WriterAsync(Payments, token);
        var approving = await Assert.ThrowsAsync<IOException>(() =>
            new ApproveProposalUseCase(proposals, proposals, unreadable).HandleAsync(new ApproveProposalCommand(Id, Payments), token));
        var checking = await Assert.ThrowsAsync<IOException>(() =>
            new CheckDeliveryUseCase(proposals, unreadable).HandleAsync(new CheckDeliveryQuery(Id.Value, Payments), token).AsTask());

        Assert.Same(failure, Assert.Throws<IOException>(() => writer.Write(Submitted())));
        Assert.Same(failure, approving);
        Assert.Same(failure, checking);
    }

    [Fact]
    public async Task AnApprovalWithPendingItemsIsRefusedBeforeTheLanguageIsEverNeeded()
    {
        InMemoryProposalRepository proposals = new();
        proposals.Save(Submitted());
        var unreadable = Sources(new UnreadableLanguages(new IOException("config.yaml is not YAML")));

        await Assert.ThrowsAsync<ApprovalRefusedException>(() =>
            new ApproveProposalUseCase(proposals, proposals, unreadable).HandleAsync(new ApproveProposalCommand(Id, Payments), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ACancelledLanguageReadStopsTheWriterInsteadOfBeingKeptForLater()
    {
        var sources = Sources(new UnreadableLanguages(new OperationCanceledException()));

        await Assert.ThrowsAsync<OperationCanceledException>(() => sources.WriterAsync(Payments, TestContext.Current.CancellationToken).AsTask());
    }

    private static readonly ProposalId Id = new("p-1");

    private static IDeliverySources Sources(IPullRequestLanguagesGateway languages) =>
        DeliveryGates.Sources(DeliveryGates.KeepFiles, languages, new ScriptedDeliveryChecks());

    private static async Task<InMemoryProposalRepository> Accepted()
    {
        InMemoryProposalRepository proposals = new();
        proposals.Save(Submitted());
        await new AcceptItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .HandleAsync(new AcceptItemCommand(Id, Payments, new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Reviewer("Lina")),
                TestContext.Current.CancellationToken);
        return proposals;
    }

    private sealed class SameLanguageGateway : IPullRequestLanguagesGateway
    {
        public Language Of(TeamSpaceId teamSpaceId) => Language.English;

        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language.English);
    }

    private sealed class UnreadableLanguages(Exception failure) : IPullRequestLanguagesGateway
    {
        public Language Of(TeamSpaceId teamSpaceId) => throw failure;

        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromException<Language>(failure);
    }

    private sealed class EmptyArchive : IArchiveWriterGateway
    {
        public byte[] Pack(ProposedFiles files) => [1];

        public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Pack(files));
    }

    private static CheckReport Report(DeliveryCandidate candidate) =>
        new(candidate, new CheckResults([.. Enum.GetValues<DeliveryCheck>().Select(CheckResult.Passed)]));

    private static DeliveryCandidate Candidate() => new(new DeliveryContent(Content(), new PullRequestText("foundry: examples", "")), null);

    private static ProposedContent Content() =>
        new(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
            new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]), new CoverageReport([]));

    private static Aggregate Submitted() =>
        Aggregate.Submit(
            Id,
            Payments,
            Content(),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))],
            [],
            []);
}
