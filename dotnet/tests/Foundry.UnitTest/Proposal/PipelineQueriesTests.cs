using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The coverage query of a pipeline generation on what a proposal would let out (E1.6, E1.13): it leaves out a rejected
/// item and keeps an operation no item covers. Port of PipelineQueriesTest.java; the item is rejected through the proposal
/// itself, where Java went through <c>RejectItemHandler</c> (EP-011-S11 proposal half), which journals and commits it.
/// </summary>
public sealed class PipelineQueriesTests
{
    private static readonly ProposalId Pipeline = new("proposal-pipeline-queries");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly OperationKey List = new("GET /orders");
    private static readonly OperationKey Create = new("POST /orders");
    private static readonly OperationKey Delete = new("DELETE /orders/{id}");
    private static readonly OperationKey Cancel = new("POST /orders/{id}/cancel");
    private static readonly ReviewItemKey Rejected = new(Delete, new ItemName("declared-error-404"));

    private readonly InMemoryProposalRepository proposals = new();

    [Fact]
    public void TheCoverageListsTheTechniquesOfTheItemsThatWouldLeaveForEachOperationGiven()
    {
        SubmitAndReject();

        var report = new ReportOperationCoverageUseCase(proposals)
            .Handle(new ReportOperationCoverageQuery(Pipeline, Payments, new ValueList<OperationKey>(new[] { Cancel, List, Create, Delete })));

        Assert.Equal(
            [
                new OperationCoverage(Cancel, []),
                new OperationCoverage(List, Techniques("nominal", "boundary-values")),
                new OperationCoverage(Create, Techniques("constraint-negative")),
                new OperationCoverage(Delete, []),
            ],
            report.Operations);
        Assert.Equal(4, report.OperationCount());
        Assert.Equal(1, report.WithNominal());
        Assert.Equal(1, report.WithError());
        Assert.Equal(1, report.CoveredBy(new TechniqueCode("boundary-values")));
    }

    private void SubmitAndReject()
    {
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pipeline.Value, Payments, "Order API", "1.0", "order-api-1.0",
            [new SubmittedFile("examples/order-api-1.0.examples.yaml", string.Empty)],
            [
                new ReviewItemDraft(List, "nominal", "nominal"),
                new ReviewItemDraft(List, "boundary.values quantity 1", "boundary-values"),
                new ReviewItemDraft(List, "nominal-required-only", "nominal"),
                new ReviewItemDraft(Create, "constraint-negative-quantity", "constraint-negative"),
                new ReviewItemDraft(Delete, Rejected.ItemName.Value, "declared-error"),
            ]));
        var proposal = proposals.Find(Pipeline, Payments)!;
        proposal.Decide(Rejected, new Ruling(Verdict.Rejected(new DecisionReason("doublon")), new DecisionStamp(new Reviewer("Karim"), DateTimeOffset.Parse("2026-11-16T10:30:00Z", System.Globalization.CultureInfo.InvariantCulture))));
        proposals.Save(proposal);
    }

    private static ValueList<TechniqueCode> Techniques(params string[] codes) => new(codes.Select(code => new TechniqueCode(code)));
}
