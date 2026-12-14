using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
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
/// What pull-request-from-review.feature does not reach (E4.3): a pull request the forge pinned is handed to the team's
/// rule of automatic merge, whose failure is logged as a printable line while the opening stands.
/// </summary>
public sealed class OpenPullRequestTests
{
    private static readonly TeamSpaceId ClaimsQa = new("claims-qa-team");
    private static readonly ProposalId Claims = new("claims-api-0.9");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");
    private static readonly ReviewItemKey Example = new(new OperationKey("POST /claims"), new ItemName("claim 1"));

    [Fact]
    public async Task APinnedPullRequestGoesToTheRuleOfAutomaticMergeWhoseFailureIsLoggedPrintable()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        FixedDecisionClock clock = new();
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Claims.Value, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]));
        await new AcceptItemUseCase(proposals, proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        List<ScheduleAutomaticMergeCommand> scheduled = [];
        RecordedWarnings log = new();
        OpenPullRequestUseCase openPullRequest = new(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            (command, _) =>
            {
                scheduled.Add(command);
                throw new InvalidOperationException("rule\nforged line");
            },
            TraceDoubles.Journals(journal, clock), log);

        var opened = await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/claims/claims-api/pull/7"), opened.Address);
        Assert.Equal(new PullRequestPin("7", new MergeCommit("abc123")), Assert.Single(scheduled).PullRequest.Pin());
        Assert.Equal(["The pull request of proposal claims-api-0.9 opened; the team's rule of automatic merge could not take it: rule\\u000aforged line"],
            log.Messages);
    }

    /// <summary>
    /// A journal that cannot keep the opening of a pull request (E1.13) never undoes it: the pull request exists on the
    /// forge, so the person still gets its address (E1.5); the failure is logged.
    /// </summary>
    [Fact]
    public async Task AnOpeningTheJournalCannotKeepStillAnswersThePullRequest()
    {
        InMemoryProposalRepository proposals = new();
        FixedDecisionClock clock = new();
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Claims.Value, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]));
        await new AcceptItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), clock)
            .HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        FullJournal full = new();
        RecordedWarnings log = new();
        OpenPullRequestUseCase openPullRequest = new(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new AnsweringForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            (_, _) => Task.CompletedTask, TraceDoubles.Journals(full, clock), log);

        var opened = await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/claims/claims-api/pull/42"), opened.Address);
        Assert.Single(full.Asked);
        Assert.Equal([PullRequestLogTexts.JournalNotKept(Claims.Value, "journal full"), PullRequestLogTexts.DeliveredExamplesNotPinned(Claims.Value)],
            log.Messages);
    }

    /// <summary>
    /// A delivered examples journal that cannot keep the examples of a pull request (FR-104) never undoes it either: the
    /// failure is logged, the person gets its address.
    /// </summary>
    [Fact]
    public async Task AnOpeningTheDeliveredExamplesJournalCannotKeepStillAnswersThePullRequest()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        FixedDecisionClock clock = new();
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Claims.Value, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]));
        await new AcceptItemUseCase(proposals, proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        RecordedWarnings log = new();
        OpenPullRequestUseCase openPullRequest = new(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            (_, _) => Task.CompletedTask, TraceDoubles.Journals(journal, new FullDeliveries(), clock), log);

        var opened = await openPullRequest.HandleAsync(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")), TestContext.Current.CancellationToken);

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
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Claims.Value, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\noperations:\n  POST /claims:\n    claim 1:\n      response:\n        status: 422\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "declared-error")]));
        await new AcceptItemUseCase(proposals, proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Hugo")), TestContext.Current.CancellationToken);
        var acceptedAt = DateTimeOffset.Parse("2026-11-17T10:30:00Z", System.Globalization.CultureInfo.InvariantCulture);
        clock.Set(acceptedAt);
        await new AcceptItemUseCase(proposals, proposals, journal, clock).HandleAsync(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")), TestContext.Current.CancellationToken);
        RecordedWarnings log = new();
        OpenPullRequestUseCase openPullRequest = new(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            (_, _) => Task.CompletedTask, new PullRequestJournals(journal, deliveries, clock, new ApiExamplesStatuses()), log);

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
        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Open(delivery));

        public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery) =>
            new(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/42"), delivery.Branch());
    }

    private sealed class FullJournal : IDecisionJournalGateway
    {
        public List<ProposalItemDecided> Asked { get; } = [];

        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            Asked.Add(decided);
            throw new InvalidOperationException("journal full");
        }

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => [];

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
        public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened) =>
            throw new InvalidOperationException("delivered examples journal full");

        public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled) => false;

        public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) => new([], []);

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, opened);
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) =>
            ValueTask.FromResult(false);

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new ExampleDeliveries([], []));

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
    }

    private sealed class PinningForge : IPullRequestForgeGateway
    {
        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Open(delivery));

        public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery) =>
            new(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/7"), delivery.Branch(),
                new PullRequestPin("7", new MergeCommit("abc123")));
    }

    private sealed class Declared : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new([ClaimsApi]);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public RepositoryOwners Owners() => RepositoryOwners.None();
    }

    private sealed class RecordedWarnings : IPullRequestLog
    {
        public List<string> Messages { get; } = [];

        public void AutomaticMergeNotTaken(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.AutomaticMergeNotTaken(proposalId, failure));

        public void JournalNotKept(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.JournalNotKept(proposalId, failure));

        public void DeliveredExamplesNotKept(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.DeliveredExamplesNotKept(proposalId, failure));

        public void DeliveredExamplesNotPinned(string proposalId) =>
            Messages.Add(PullRequestLogTexts.DeliveredExamplesNotPinned(proposalId));
    }
}
