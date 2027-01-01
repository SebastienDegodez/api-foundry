using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.DiscardedProposals;

/// <summary>Bindings of discarded-proposals.feature: a proposal submitted to an in-memory store, whose pull requests the decision journal keeps.</summary>
[Binding]
public sealed class DiscardedProposalsSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Cart = new("cart-api-1.0");
    private static readonly ProposalId Orders = new("orders-api-1.0");
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /carts"), new ItemName("nominal"));

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly Unowned unowned = new();
    private readonly List<Exception> refusals = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^une proposition de payments-team pour cart-api$")]
    public Task Proposed() => new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Cart, Payments, "cart-api", "1.0", Cart.Value,
        [new SubmittedFile("examples/cart-api-1.0.examples.yaml", "kind: APIExamples\n")], [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal"),
            new ReviewItemDraft(Example.Operation, "empty cart", "nominal")]), Token);

    [Given(@"^la pull request (\d+) ouverte depuis la proposition$")]
    public void Opened(string number) => Open(Cart, number);

    [Given(@"^la pull request (\d+) ouverte depuis une autre proposition$")]
    public void OpenedElsewhere(string number) => Open(Orders, number);

    [Given(@"^la proposition approuvée$")]
    public Task Approved() => ApproveAfter(Verdict.Accepted());

    [Given(@"^la proposition approuvée, tous ses exemples rejetés$")]
    public Task ApprovedEmpty() => ApproveAfter(Verdict.Rejected(DecisionReason.None()));

    [Given(@"^tous ses exemples rejetés$")]
    public Task Rejected() => Decide(Verdict.Rejected(DecisionReason.None()));

    [Given(@"^la proposition approuvée, puis oubliée à son échéance$")]
    public async Task Forgotten()
    {
        await Approved();
        await proposals.RemoveAsync(Cart, Payments, Token);
    }

    [Given(@"^la proposition déjà retirée$")]
    public async Task Discarded()
    {
        await Discards("Contributrice", Payments.Value);
        Assert.Empty(refusals);
    }

    [Given(@"^plus aucune équipe ne possède cart-api$")]
    public void OwnedByNobody() => unowned.Names.Add(new ApiName("cart-api"));

    [Given(@"^une autre proposition déjà retirée de payments-team$")]
    public void DiscardedElsewhere() => Journal(Orders, Verdict.ProposalDiscarded());

    [When(@"^.+, (Contributrice|Lecteur|Agent) de (\S+), retire la proposition$")]
    public Task Discards(string role, string space) => Discard(role, space, Cart);

    [When(@"^.+, (Contributrice) de (\S+), retire une proposition inconnue$")]
    public Task DiscardsAnUnknownOne(string role, string space) => Discard(role, space, new ProposalId("unknown"));

    private async Task Discard(string role, string space, ProposalId proposal)
    {
        var user = role switch
        {
            "Lecteur" => SignedInUser.ReaderOf(space),
            "Agent" => SignedInUser.AgentOf(new TeamSpaceId(space), [new TeamSpaceId(space)]),
            _ => SignedInUser.MemberOf(space),
        };
        var refused = await Record.ExceptionAsync(() => new DiscardProposalUseCase(new ProposalAccess(proposals, user, unowned), journal, clock, new ProposalLocks())
            .HandleAsync(new DiscardProposalCommand(proposal, Payments, new Reviewer("Claire")), Token));
        if (refused is not null)
        {
            refusals.Add(refused);
        }
    }

    [Then(@"^payments-team n'a plus de proposition$")]
    public void NoneLeft()
    {
        NoneRefused();
        Assert.Empty(proposals.AllIn(Payments));
    }

    [Then(@"^le journal dit pour ses (\d+) exemples que Claire l'a retirée$")]
    public async Task Journaled(int examples)
    {
        var told = (await journal.DecisionsAsync(Payments, Token)).Where(decided => decided.Discards(Cart)).ToList();
        Assert.Equal(examples, told.Select(decided => decided.Item.Key).Distinct().Count());
        Assert.Equal(examples, told.Count);
        Assert.All(told, decided => Assert.Equal(new DecisionStamp(new Reviewer("Claire"), clock.Now()), decided.Ruling.Stamp));
    }

    [Then(@"^le retrait est refusé : payments-team n'a pas cette proposition$")]
    public void RefusedAsUnknown() => Assert.IsType<ProposalNotFoundException>(Assert.Single(refusals));

    [Then(@"^le retrait est refusé : la proposition est approuvée$")]
    public void RefusedOnceApproved() => Assert.IsType<ProposalAlreadyApprovedException>(Assert.Single(refusals));

    [Then(@"^payments-team garde sa proposition$")]
    public void Kept() => Assert.Single(proposals.AllIn(Payments));

    [Then(@"^aucun retrait n'est refusé$")]
    public void NoneRefused() => Assert.Empty(refusals);

    [Then(@"^le retrait est refusé : la pull request (\d+) en est ouverte$")]
    public void RefusedForItsPullRequest(string number) => Assert.Equal(AddressOf(number), Assert.IsType<ProposalDeliveredException>(Assert.Single(refusals)).PullRequest);

    [Then(@"^le retrait est refusé : il manque « API : Modifier » dans (\S+)$")]
    public void RefusedToAReader(string space) => Assert.Equal(space, Assert.IsType<ReaderMayNotChangeException>(Assert.Single(refusals)).TeamSpace);

    [Then(@"^le retrait est refusé : (\S+) n'est pas son espace$")]
    public void RefusedElsewhere(string space) => Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(Assert.Single(refusals)).TeamSpace);

    [Then(@"^le retrait est refusé : une personne doit le faire$")]
    public void RefusedToAnAgent() => Assert.IsType<ReviewNeedsAPersonException>(Assert.Single(refusals));

    private async Task Decide(Verdict verdict)
    {
        var proposal = proposals.Find(Cart, Payments)!;
        foreach (var item in new[] { Example, Example with { ItemName = new ItemName("empty cart") } })
        {
            journal.Record(Payments, proposal.Decide(item, new Ruling(verdict, new DecisionStamp(new Reviewer("Claire"), clock.Now()))));
        }

        await proposals.CommitAsync(proposal, Token);
    }

    private async Task ApproveAfter(Verdict verdict)
    {
        await Decide(verdict);
        await new ApproveProposalUseCase(proposals.ToChange(), proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()))
            .HandleAsync(new ApproveProposalCommand(Cart, Payments), Token);
    }

    private void Open(ProposalId proposal, string number) => Journal(proposal, Verdict.PullRequestOpened(new DecisionReason(AddressOf(number))));

    private void Journal(ProposalId proposal, Verdict verdict) => journal.Record(Payments, new ProposalItemDecided(new DecidedItem(proposal, Example),
        new Ruling(verdict, new DecisionStamp(new Reviewer("Claire"), DateTimeOffset.UnixEpoch))));

    private static string AddressOf(string number) => "https://github.com/payments/cart-api/pull/" + number;
}
