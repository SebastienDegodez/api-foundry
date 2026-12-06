using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// Port of CorrectionMemoryFailureTest.java: a correction is committed and journaled before the team memory learns it
/// (E4.2); a memory journal that cannot be written never refuses the correction, and is logged.
/// </summary>
public sealed class CorrectItemTests
{
    private static readonly ProposalId Pastry = new("api-pastry-2.0-editor");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ReviewItemKey Price = new(new OperationKey("PATCH /pastries/{name}"), new ItemName("Price at minimum"));

    [Fact]
    public void AMemoryThatCannotLearnLeavesTheCorrectionSavedAndIsLogged()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        RecordedWarnings log = new();
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", Pastry.Value,
            [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", "")],
            [new ReviewItemDraft(Price.Operation, Price.ItemName.Value, "boundary-values", null, [new ValueDraft("request.body.price", "0.01", "technique")], [])]));
        CorrectItemUseCase correctItem = new(proposals, proposals, journal, new FixedDecisionClock(),
            new ExampleEditing(new Conformance((delivery, key, edit) => ConformanceFindings.None()), new Corrector((files, key, correction) => files)),
            new RememberCorrectionUseCase(new BrokenJournal()), log);

        correctItem.Handle(new CorrectItemCommand(Pastry, Payments, Price, new Reviewer("Claire"), new Correction("request.body.price", "0.10")));

        Assert.Contains(new ValueProvenance("request.body.price", "0.10", "reviewer"),
            new RetrieveProposalUseCase(proposals).Handle(new RetrieveProposalQuery(Pastry, Payments)).Items[0].Values);
        Assert.Single(journal.Decisions(Payments));
        Assert.Equal(["The team memory of payments-team did not learn a correction: IOException"], log.Messages);
    }

    private sealed class BrokenJournal : IMemoryJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => throw new IOException("disk full");

        public TeamMemory Memory(TeamSpaceId teamSpaceId) => new([]);
    }

    private sealed class RecordedWarnings : ICorrectionLog
    {
        public List<string> Messages { get; } = [];

        public void MemoryNotLearned(TeamSpaceId teamSpaceId, string failure) =>
            Messages.Add(CorrectionLogTexts.MemoryNotLearned(teamSpaceId, failure));
    }
}
