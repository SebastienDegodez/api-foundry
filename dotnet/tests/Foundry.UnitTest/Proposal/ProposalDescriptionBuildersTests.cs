using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What a proposal tells its read models: its identity to the review and to the delivery preview, its approval to the
/// preview, the text frozen at approval to the pull request description, and the preview's lines whatever their endings.
/// </summary>
public sealed class ProposalDescriptionBuildersTests
{
    private static readonly ProposalId Proposal = new("proposal-1");

    private static readonly ProposedContent Content = new(
        new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
        new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
        new CoverageReport([]));

    [Fact]
    public void TheReviewIsThatOfTheProposalItDescribes()
    {
        ProposalReviewBuilder review = new(ReviewThreshold.Unset);
        review.IdentifiedBy(Proposal);
        review.Content(Content);

        Assert.Equal(Proposal, review.Build().ProposalId);
    }

    [Fact]
    public void ThePreviewIsThatOfTheProposalItDescribesAndTellsItIsApproved()
    {
        DeliveryPreviewBuilder preview = new();
        preview.IdentifiedBy(Proposal);
        preview.Content(Content);
        preview.Approved(true);

        var built = preview.Build(new ProposedFiles([]), new DeliveryVerdict(true, []));

        Assert.Equal((Proposal, true), (built.ProposalId, built.Approved));
    }

    [Fact]
    public void ThePreviewCutsAFileAtEachLineBreakWhateverItsKind()
    {
        DeliveryPreviewBuilder preview = new();
        preview.IdentifiedBy(Proposal);
        preview.Content(Content);

        var file = preview.Build(new ProposedFiles([new ProposedFile("a.yaml", "first\r\nsecond\rthird\nfourth\n")]),
            new DeliveryVerdict(true, [])).Files.Single();

        Assert.Equal(["first", "second", "third", "fourth"], file.Diff.Select(line => line.Text).ToList());
    }

    [Fact]
    public void ThePullRequestDescriptionOfAnApprovedProposalIsTheTextFrozenAtApproval()
    {
        PullRequestDescriptionBuilder description = new();
        description.IdentifiedBy(Proposal);
        description.Content(Content);
        description.ApprovedPullRequestText(new PullRequestText("frozen", "as approved"));

        var built = description.Build(Language.English, null!);

        Assert.Equal((new PullRequestText("frozen", "as approved"), true), (built.Text, built.Edited));
    }
}
