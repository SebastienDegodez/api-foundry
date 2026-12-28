namespace Foundry.UnitTest.Proposal;

using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.NominalExamples;
using Aggregate = Foundry.Domain.Proposal.Proposal;

/// <summary>
/// What a team space that writes nothing gets (E4.3, E1.13, PRD §19): the default threshold, 0.80, valid; no automatic
/// merge unless the team writes it; no automatic acceptance for a review read against a threshold alone; and nothing read
/// from a configuration Foundry cannot read.
/// </summary>
public sealed class AcceptanceDefaultsTests
{
    private static readonly ProposalId Pastry = new("api-pastry-2.0");
    private static readonly TeamSpaceId Payments = new("payments-team");

    private static readonly ProposedContent Content = new(
        new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
        new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
        new CoverageReport([]));

    [Fact]
    public void TheThresholdOfATeamSpaceThatNamesNoneIsTheDefaultOneValid() =>
        Assert.Equal(new ReviewThreshold(0.80m, true), ReviewThreshold.Unset);

    [Fact]
    public void ASettingThatSaysNothingOfTheMergeAllowsNone()
    {
        AcceptanceSetting setting = new(true, ReviewThreshold.Unset);

        Assert.NotNull(setting.Rule());
        Assert.False(setting.MergeAllowed);
        Assert.False(setting.AllowsMerge());
    }

    [Fact]
    public void AReviewBuiltAgainstAThresholdAloneAllowsNoAutomaticAcceptance()
    {
        ProposalReviewBuilder review = new(ReviewThreshold.Unset);
        review.IdentifiedBy(Pastry);
        review.Content(Content);

        Assert.False(review.Build().AutomaticAcceptance);
    }

    [Fact]
    public async Task AProposalReadAgainstTheTeamsThresholdAloneAllowsNoAutomaticAcceptance()
    {
        InMemoryProposalRepository proposals = new();
        proposals.Save(Aggregate.Submit(Pastry, Payments, new ProposedDelivery(Content, null),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("pastries")), new Provenance("nominal"))], [], []));

        var review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken);

        Assert.Equal((0.80m, false, false), (review.Threshold, review.ThresholdInvalid, review.AutomaticAcceptance));
    }

    [Fact]
    public void AConfigurationFoundryCannotReadGivesNothing() =>
        Assert.Equal(new ConfiguredSettings(false, null, null, null), ConfiguredSettings.Unread());
}
