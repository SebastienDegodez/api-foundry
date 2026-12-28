using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The notes the generation report lists (#615): those on the values of the items that leave, in item order; a rejected
/// item's notes no longer concern the delivery.
/// </summary>
public sealed class ReportValueNotesTests
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly ProposalId Proposal = new("notes-1");
    private static readonly OperationKey OpenItems = new("GET /customers/{customerId}/open-items");

    private readonly InMemoryProposalRepository proposals = new();

    [Fact]
    public async Task TheNotesOfTheItemsThatLeaveAreListedInItemOrder()
    {
        await Submit(
            Item("nominal", new NoteDraft("response.body.type", "RequiredValueToComplete"), new NoteDraft("response.body.claimId", "GenericPlaceholder")),
            Item("declared-error-404", new NoteDraft("response.body.code", "DeducedValueToReview")),
            Item("declared-error-400"));

        var report = await new ReportValueNotesUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new ReportValueNotesQuery(Proposal, Claims), TestContext.Current.CancellationToken);

        Assert.Equal(
            [("nominal", "response.body.type", "RequiredValueToComplete"), ("nominal", "response.body.claimId", "GenericPlaceholder"), ("declared-error-404", "response.body.code", "DeducedValueToReview")],
            report.Notes.Select(line => (line.Item.ItemName.Value, line.Path, line.Reason)));
    }

    [Fact]
    public async Task ARejectedItemsNotesAreNotListed()
    {
        await Submit(Item("nominal", new NoteDraft("response.body.type", "RequiredValueToComplete")), Item("declared-error-404", new NoteDraft("response.body.code", "RequiredValueToComplete")));
        await new RejectItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock()).HandleAsync(
            new RejectItemCommand(Proposal, Claims, new ReviewItemKey(OpenItems, new ItemName("nominal")), new Reviewer("Claire"), new DecisionReason("doublon")), TestContext.Current.CancellationToken);

        var report = await new ReportValueNotesUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new ReportValueNotesQuery(Proposal, Claims), TestContext.Current.CancellationToken);

        Assert.Equal(["declared-error-404"], report.Notes.Select(line => line.Item.ItemName.Value));
    }

    [Fact]
    public async Task AnUnknownProposalIsNotFound()
    {
        await Assert.ThrowsAsync<ProposalNotFoundException>(async () => await new ReportValueNotesUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new ReportValueNotesQuery(Proposal, Claims), TestContext.Current.CancellationToken));
    }

    private static ReviewItemDraft Item(string name, params NoteDraft[] notes) =>
        new(OpenItems, name, name, null, [], [.. notes]);

    private async Task Submit(params ReviewItemDraft[] items) =>
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Proposal, Claims, "Claims", "1.0",
            "claims-1.0", [], [.. items], [], [], [], new SubmittedFile("claims.yaml", "openapi: 3.0.3")), TestContext.Current.CancellationToken);
}
