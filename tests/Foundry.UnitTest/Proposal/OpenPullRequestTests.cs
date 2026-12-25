using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.Shared;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What pull-request-from-review.feature does not reach (E4.3, E1.13): a pull request the forge pinned is published to the
/// team's rule of automatic merge and read back from the journal; whatever the journals cannot keep is logged while the
/// opening stands.
/// </summary>
public sealed class OpenPullRequestTests
{
    private static readonly TeamSpaceId ClaimsQa = new("claims-qa-team");
    private static readonly ProposalId Claims = new("claims-api-0.9");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");
    private static readonly ReviewItemKey Example = new(new OperationKey("POST /claims"), new ItemName("claim 1"));

    [Fact]
    public async Task APinnedPullRequestIsPublishedToTheRuleOfAutomaticMergeAndReadBackFromTheJournal()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        FixedDecisionClock clock = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Claims, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), TestContext.Current.CancellationToken);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        PublishedEvents events = new();
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            TraceDoubles.Journals(journal, clock, events));

        await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);
        var opened = await TraceDoubles.RetrieveOpenedPullRequest(proposals, journal)
            .HandleAsync(new RetrieveOpenedPullRequestQuery(Claims, ClaimsQa), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/claims/claims-api/pull/7"), opened.Address);
        Assert.Equal(new PullRequestOpened(opened.Branch.Value, opened.Address.ToString()), events.Published[0]);
        Assert.Equal(new PullRequestPin("7", new MergeCommit("abc123")), Assert.IsType<ProposalPullRequestOpened>(events.Published[1]).PullRequest.Pin());
    }

    /// <summary>
    /// The repository stays the team's, but the API of the proposal was assigned to another team since (A4.1): nothing is approved and
    /// the forge is not asked.
    /// </summary>
    [Fact]
    public async Task AProposalOfAnApiAssignedToAnotherTeamIsRefusedBeforeItIsApproved()
    {
        InMemoryProposalRepository proposals = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Claims, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), TestContext.Current.CancellationToken);
        Assigned assigned = new();
        assigned.Give("Claims API", "orders-team");
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())), assignments: assigned);

        var refusal = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(() => openPullRequest.HandleAsync(
            new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"), new Reviewer("Lina")), TestContext.Current.CancellationToken));

        Assert.Equal([new TeamSpaceId("orders-team")], refusal.Owner.Teams);
        Assert.False((await proposals.FindAsync(Claims, ClaimsQa, TestContext.Current.CancellationToken))!.IsApproved());
    }

    /// <summary>
    /// A journal that cannot keep the opening of a pull request (E1.13) never undoes it: the pull request exists on the
    /// forge and its opening is published with its address (E1.5); the failure is logged, and the opening cannot be read
    /// back from the journal.
    /// </summary>
    [Fact]
    public async Task AnOpeningTheJournalCannotKeepStillStandsAndIsPublished()
    {
        InMemoryProposalRepository proposals = new();
        FixedDecisionClock clock = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Claims, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), TestContext.Current.CancellationToken);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), clock)
            .HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        FullJournal full = new();
        RecordedWarnings log = new();
        PublishedEvents events = new();
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new AnsweringForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            TraceDoubles.Journals(full, clock, events, log));

        await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);

        Assert.Equal("https://github.com/claims/claims-api/pull/42", Assert.IsType<PullRequestOpened>(Assert.Single(events.Published)).Url);
        Assert.Equal(Claims.Value, (await Assert.ThrowsAsync<OpenedPullRequestNotFoundException>(() => TraceDoubles.RetrieveOpenedPullRequest(proposals, full)
            .HandleAsync(new RetrieveOpenedPullRequestQuery(Claims, ClaimsQa), TestContext.Current.CancellationToken).AsTask())).Subject);
        Assert.Single(full.Asked);
        Assert.Equal([PullRequestLogTexts.JournalNotKept(Claims.Value, "journal full"), PullRequestLogTexts.DeliveredExamplesNotPinned(Claims.Value)],
            log.Messages);
    }

    /// <summary>
    /// A delivered examples journal that cannot keep the examples of a pull request (FR-104) never undoes it either: the
    /// failure is logged, the person reads its address back from the decision journal.
    /// </summary>
    [Fact]
    public async Task AnOpeningTheDeliveredExamplesJournalCannotKeepStillAnswersThePullRequest()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        FixedDecisionClock clock = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Claims, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), TestContext.Current.CancellationToken);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        RecordedWarnings log = new();
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            TraceDoubles.Journals(journal, new FullDeliveries(), clock, log));

        await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);
        var opened = await TraceDoubles.RetrieveOpenedPullRequest(proposals, journal)
            .HandleAsync(new RetrieveOpenedPullRequestQuery(Claims, ClaimsQa), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/claims/claims-api/pull/7"), opened.Address);
        Assert.Equal([PullRequestLogTexts.DeliveredExamplesNotKept(Claims.Value, "delivered examples journal full")], log.Messages);
    }

    /// <summary>
    /// The opening keeps of each example the instant of its last acceptance by a person and the status of its response the
    /// delivered APIExamples files give (FR-102, FR-104): what the catalogue shows as « relu par … le … » and as an error.
    /// </summary>
    [Fact]
    public async Task TheOpeningKeepsTheInstantOfTheLastAcceptanceAndTheStatusOfTheResponseOfEachExample()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        InMemoryDeliveredExamplesJournal deliveries = new();
        FixedDecisionClock clock = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Claims, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\noperations:\n  POST /claims:\n    claim 1:\n      response:\n        status: 422\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "declared-error")]), TestContext.Current.CancellationToken);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Hugo")), TestContext.Current.CancellationToken);
        var acceptedAt = DateTimeOffset.Parse("2026-11-17T10:30:00Z", System.Globalization.CultureInfo.InvariantCulture);
        clock.Set(acceptedAt);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        RecordedWarnings log = new();
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            new PullRequestJournals(journal, deliveries, clock, new ApiExamplesStatuses(), new PublishedEvents(), log));

        await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"), new Reviewer("Lina")), TestContext.Current.CancellationToken);

        var review = Assert.Single(deliveries.Journal(ClaimsQa).Entries()).Opened.Example.Review;
        Assert.Equal((new Reviewer("Lina"), (DateTimeOffset?)acceptedAt, "422", "declared-error"),
            (review.Reviewer, review.Acceptance.At, review.Production.Status, review.Production.Technique));
        Assert.Empty(log.Messages);
    }

    public static TheoryData<string?, string> Texts => new()
    {
        { "plain", "plain" },
        { "a" + (char)0x0D + (char)0x0A + "b" + (char)0x09 + "c", "a\\u000d\\u000ab\\u0009c" },
        { "x" + (char)0x2028 + "y" + (char)0x2029 + "z" + (char)0x85, "x\\u2028y\\u2029z\\u0085" },
        { null, "null" },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void APrintableTextEscapesEveryControlCharacter(string? text, string printable) => Assert.Equal(printable, Printable.Of(text));

    private sealed class AnsweringForge : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new OpenedPullRequest(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/42"), delivery.Branch()));

    }

    private sealed class FullJournal : IDecisionJournalGateway
    {
        public List<ProposalItemDecided> Asked { get; } = [];

        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            Asked.Add(decided);
            throw new InvalidOperationException("journal full");
        }

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, decided);
            return ValueTask.CompletedTask;
        }

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposalItemDecided>>([]);
    }

    private sealed class FullDeliveries : IDeliveredExamplesJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
            ValueTask.FromException(new InvalidOperationException("delivered examples journal full"));

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) =>
            ValueTask.FromResult(false);

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new ExampleDeliveries([], []));

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
    }

    private sealed class PinningForge : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new OpenedPullRequest(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/7"), delivery.Branch(),
                new PullRequestPin("7", new MergeCommit("abc123"))));

    }

    private sealed class Declared : IInMemoryRepositories
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new([ClaimsApi]);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }

    private sealed class RecordedWarnings : IPullRequestLog
    {
        public List<string> Messages { get; } = [];

        public void JournalNotKept(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.JournalNotKept(proposalId, failure));

        public void DeliveredExamplesNotKept(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.DeliveredExamplesNotKept(proposalId, failure));

        public void DeliveredExamplesNotPinned(string proposalId) =>
            Messages.Add(PullRequestLogTexts.DeliveredExamplesNotPinned(proposalId));
    }
}
