using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
// Bindings of pull-request-from-review.feature: the scenarios enter through the use cases the Review and Preview screens
// call (AcceptItem, EditPullRequestDescription, OpenPullRequest), with an in-memory proposal store and decision journal, a
// fixed clock, the scripted double of the gateway IDeliveryChecks and an in-memory forge. Scenario names start with their
// number (S1_, S2_).
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Reqnroll;

namespace Foundry.UnitTest.PullRequestDelivery;

[Binding]
public sealed class PullRequestFromReviewSteps
{
    private static readonly TeamSpaceId ClaimsQa = new("claims-qa-team");
    private static readonly ProposalId Proposal = new("c1a1e5a0-0906-4b8e-9c3a-0e5f1a2b3c4d");
    private static readonly Reviewer Lina = new("Lina");
    private static readonly Dictionary<string, DeliveryCheck> Checks = new()
    {
        ["APIExamples valid against the v1alpha1 schema"] = DeliveryCheck.ApiExamplesValid,
    };

    private static readonly ReviewItemDraft[] SixExamples =
        [.. Enumerable.Range(1, 6).Select(number => new ReviewItemDraft(new OperationKey("POST /claims"), "claim " + number, "nominal"))];

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly InMemoryForge forge = new();
    private readonly List<TeamBinding> bindings = [];
    private readonly OpenPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedPullRequestUseCase retrieveOpened;

    private OpenedPullRequest? opened;
    private Exception? refusal;

    public PullRequestFromReviewSteps()
    {
        openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals,
            DeliveryGates.Sources(DeliveryGates.KeepFiles, checks), forge,
            AdminBindings.DeclaredAndBound(new DeclaredRepositories(
                new RepositoryName(Forge.GitHub, "claims/claims-api"), new RepositoryName(Forge.GitHub, "payments/order-api"))),
            new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new Bindings(bindings))), TraceDoubles.Journals(journal, clock));
        retrieveOpened = TraceDoubles.RetrieveOpenedPullRequest(proposals, journal);
    }

    [Given(@"^the proposal of Claims API 0.9 holds 6 examples Lina accepted$")]
    public async Task SixExamplesLinaAccepted()
    {
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Proposal, ClaimsQa, "Claims API", "0.9",
            "claims-api-0.9",
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n")],
            [.. SixExamples], [], [], [], null), TestContext.Current.CancellationToken);
        AcceptItemUseCase accept = new(proposals.ToChange(), proposals, journal, clock);
        foreach (var example in SixExamples)
        {
            await accept.HandleAsync(new AcceptItemCommand(Proposal, ClaimsQa, new ReviewItemKey(example.Operation, new ItemName(example.ItemName)), Lina), TestContext.Current.CancellationToken);
        }
    }

    [Given(@"^Lina reviewed the pull request title ""([^""]+)"" and description ""([^""]+)""$")]
    public async Task LinaReviewedTheText(string title, string body) =>
        await new EditPullRequestDescriptionUseCase(proposals.ToChange(), proposals).HandleAsync(new EditPullRequestDescriptionCommand(Proposal, ClaimsQa, title, body), TestContext.Current.CancellationToken);

    [Given(@"^the check ""([^""]+)"" fails on ""([^""]+)""$")]
    public void TheCheckFails(string check, string path) =>
        checks.Finds(Checks[check], new CheckFinding(FindingReason.UnknownProperty, path, "operations"));

    [Given(@"^an administrator bound ""([^""]+)"" to the team ""([^""]+)""$")]
    public void AnAdministratorBound(string repository, string team) =>
        bindings.Add(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    [When(@"^Lina opens the pull request onto ""([^""]+)"" of ""([^""]+)""$")]
    public async Task LinaOpensThePullRequest(string @base, string repository)
    {
        try
        {
            await openPullRequest.HandleAsync(new OpenPullRequestCommand(Proposal, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, repository, @base), Lina), TestContext.Current.CancellationToken);
            opened = await retrieveOpened.HandleAsync(new RetrieveOpenedPullRequestQuery(Proposal, ClaimsQa), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is DeliveryBlockedException or ForgeRepositoryNotFoundException or RepositoryOwnedByAnotherTeamException)
        {
            refusal = refused;
        }
    }

    [Then(@"^the forge opened the pull request titled ""([^""]+)"" described ""([^""]+)""$")]
    public void TheForgeOpenedThePullRequest(string title, string body)
    {
        Assert.Single(forge.Sent);
        Assert.Equal([title, body], [forge.Sent[0].Description().Title.Value, forge.Sent[0].Description().Body.Value]);
    }

    [Then(@"^the journal traces (\d+) openings of ""([^""]+)"" by ""([^""]+)""$")]
    public void TheJournalTracesTheOpenings(int count, string address, string person)
    {
        Assert.NotNull(opened);
        Assert.Equal(new Uri(address), opened.Address);
        var openings = Openings();
        Assert.Equal(count, openings.Count);
        Assert.Equal([(address, person, clock.Now())],
            openings.Select(decided => (decided.Ruling.Verdict.Reason.Text, decided.Ruling.Stamp.Reviewer.Name, decided.Ruling.Stamp.DecidedAt))
                .Distinct());
        Assert.Equal(SixExamples.Select(example => example.ItemName), openings.Select(decided => decided.Item.Key.ItemName.Value));
    }

    [Then(@"^nothing is opened and the refusal names the failed check ""([^""]+)""$")]
    public void TheRefusalNamesTheFailedCheck(string check)
    {
        var blocked = Assert.IsType<DeliveryBlockedException>(refusal);
        Assert.Equal([Checks[check]], blocked.Failed().Select(result => result.Check));
        NothingOpened();
    }

    [Then(@"^nothing is opened and the refusal names the repository ""([^""]+)"" of the team ""([^""]+)""$")]
    public void TheRefusalNamesTheOwner(string repository, string team)
    {
        var refused = Assert.IsType<RepositoryOwnedByAnotherTeamException>(refusal);
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), refused.Repository);
        Assert.Equal([new TeamSpaceId(team)], refused.Owner.Teams);
        NothingOpened();
    }

    [Then(@"^nothing is opened and the refusal says Foundry does not reach ""([^""]+)"" of ""([^""]+)""$")]
    public void TheRefusalSaysNotReached(string @base, string repository)
    {
        var refused = Assert.IsType<ForgeRepositoryNotFoundException>(refusal);
        Assert.Equal(RepositoryBranch.Of(Forge.GitHub, repository, @base), refused.Base);
        NothingOpened();
    }

    [Then(@"^the journal traces no opening$")]
    public void TheJournalTracesNoOpening() => Assert.Empty(Openings());

    private void NothingOpened()
    {
        Assert.Null(opened);
        Assert.Empty(forge.Sent);
    }

    private List<ProposalItemDecided> Openings() =>
        [.. journal.Decisions(ClaimsQa).Where(decided => decided.Ruling.Verdict.Decision == VerdictKind.PullRequestOpened)];

    /// <summary>The forge of the tests: keeps what it was sent and answers a pull request numbered in sending order.</summary>
    private sealed class InMemoryForge : IPullRequestForgeGateway
    {
        public List<Foundry.Domain.Proposal.PullRequestDelivery> Sent { get; } = [];

        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Open(delivery));

        public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery)
        {
            Sent.Add(delivery);
            return new OpenedPullRequest(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/" + Sent.Count),
                delivery.Branch());
        }
    }

    private sealed class DeclaredRepositories(params RepositoryName[] repositories) : IInMemoryRepositories
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new(repositories);
    }

    private sealed class Bindings(List<TeamBinding> bindings) : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));
    }
}
