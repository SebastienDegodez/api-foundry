using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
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
    public void TheNotesOfTheItemsThatLeaveAreListedInItemOrder()
    {
        Submit(
            Item("nominal", new NoteDraft("response.body.type", "RequiredValueToComplete"), new NoteDraft("response.body.claimId", "GenericPlaceholder")),
            Item("declared-error-404", new NoteDraft("response.body.code", "DeducedValueToReview")),
            Item("declared-error-400"));

        var report = new ReportValueNotesUseCase(proposals).Handle(new ReportValueNotesQuery(Proposal, Claims));

        Assert.Equal(
            [("nominal", "response.body.type", "RequiredValueToComplete"), ("nominal", "response.body.claimId", "GenericPlaceholder"), ("declared-error-404", "response.body.code", "DeducedValueToReview")],
            report.Notes.Select(line => (line.Item.ItemName.Value, line.Path, line.Reason)));
    }

    [Fact]
    public async Task ARejectedItemsNotesAreNotListed()
    {
        Submit(Item("nominal", new NoteDraft("response.body.type", "RequiredValueToComplete")), Item("declared-error-404", new NoteDraft("response.body.code", "RequiredValueToComplete")));
        await new RejectItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), new FixedDecisionClock()).HandleAsync(
            new RejectItemCommand(Proposal, Claims, new ReviewItemKey(OpenItems, new ItemName("nominal")), new Reviewer("Claire"), new DecisionReason("doublon")), TestContext.Current.CancellationToken);

        var report = new ReportValueNotesUseCase(proposals).Handle(new ReportValueNotesQuery(Proposal, Claims));

        Assert.Equal(["declared-error-404"], report.Notes.Select(line => line.Item.ItemName.Value));
    }

    [Fact]
    public void AnUnknownProposalIsNotFound()
    {
        Assert.Throws<ProposalNotFoundException>(() => new ReportValueNotesUseCase(proposals).Handle(new ReportValueNotesQuery(Proposal, Claims)));
    }

    private static ReviewItemDraft Item(string name, params NoteDraft[] notes) =>
        new(OpenItems, name, name, null, [], [.. notes]);

    private void Submit(params ReviewItemDraft[] items) =>
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Proposal.Value, Claims, "Claims", "1.0",
            "claims-1.0", [], [.. items], [], [], [], new SubmittedFile("claims.yaml", "openapi: 3.0.3")));
}
