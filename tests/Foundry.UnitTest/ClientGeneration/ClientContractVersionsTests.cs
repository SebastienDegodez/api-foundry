using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The versions of an API the catalogue serves to a typed client's generator (FR-405, EP-004-S04 Q1) the scenarios of
/// locked-client-generation.feature do not reach: the one in force, or one before it that was in force; never one ranked
/// after it, nor one only proposed by a pull request that was never merged.
/// </summary>
public sealed class ClientContractVersionsTests
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2.3.0", "2.3.0", true)]
    [InlineData("2.3.0", "2.2.0", true)]
    [InlineData("2.3.0", "v2.3.0", true)]
    [InlineData("2.3.0", "2.4.0", false)]
    [InlineData("2.3.0", "3.0.0-rc1", false)]
    [InlineData("2.3.0", "beta", true)]
    [InlineData("current", "2.4.0", true)]
    public void Without_a_pull_request_a_version_was_in_force_unless_it_ranks_after_the_one_in_force(string inForce, string asked, bool served) =>
        Assert.Equal(served, Catalogue(inForce).HasBeenInForce(ApiIdentity.Of("acme-payments", asked)));

    [Fact]
    public void A_version_of_an_API_the_catalogue_does_not_hold_was_never_in_force() =>
        Assert.False(Catalogue("2.3.0").HasBeenInForce(ApiIdentity.Of("acme-ledger", "2.3.0")));

    [Fact]
    public void A_version_only_proposed_by_a_pull_request_was_never_in_force_whatever_its_rank() =>
        Assert.False(Catalogue("2.4.0", Proposal(42, "2.3.0", merged: false)).HasBeenInForce(ApiIdentity.Of("acme-payments", "2.3.0")));

    [Fact]
    public void A_version_a_merged_pull_request_proposed_was_in_force_even_when_another_one_proposed_it_too() =>
        Assert.True(Catalogue("2.4.0", Proposal(41, "2.3.0", merged: false), Proposal(42, "2.3.0", merged: true)).HasBeenInForce(ApiIdentity.Of("acme-payments", "2.3.0")));

    [Fact]
    public void A_pull_request_proposing_another_version_or_another_API_changes_nothing()
    {
        var catalogue = Catalogue("2.4.0", Proposal(42, "2.5.0", merged: false), Proposal(43, "2.3.0", merged: false, api: "acme-ledger"));

        Assert.True(catalogue.HasBeenInForce(ApiIdentity.Of("acme-payments", "2.3.0")));
    }

    [Fact]
    public void The_version_in_force_is_served_even_while_a_pull_request_proposes_it_again() =>
        Assert.True(Catalogue("2.3.0", Proposal(42, "2.3.0", merged: false)).HasBeenInForce(ApiIdentity.Of("acme-payments", "2.3.0")));

    [Fact]
    public void An_API_only_proposed_from_its_traffic_has_no_version_in_force_to_remember()
    {
        var api = new ServedApi(ApiIdentity.Of("acme-ledger", "1.0.0"), ApiProtocol.Rest);
        var proposed = CatalogueEntry.WithoutContract(api, ApiOwner.Common(), new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassedAt, null)), new ProposedShape([])));

        Assert.Empty(VersionsInForce.None.SeenIn(CatalogueEntries.Of([proposed], []), VersionComparisons.None));
    }

    // EP-007: the version an SDK follows.
    [Fact]
    public void The_version_in_force_of_an_API_is_the_one_the_catalogue_holds_unless_a_pull_request_alone_proposes_it()
    {
        var api = new ApiName("acme-payments");

        Assert.Equal("2.4.0", Catalogue("2.4.0").VersionInForceOf(api)?.Value);
        Assert.Equal("2.4.0", Catalogue("2.4.0", Proposal(42, "2.4.0", merged: true)).VersionInForceOf(api)?.Value);
        Assert.Null(Catalogue("2.4.0", Proposal(42, "2.4.0", merged: false)).VersionInForceOf(api));
        Assert.Equal("2.4.0", Catalogue("2.4.0").RememberingInForce(null).VersionInForceOf(api)?.Value);
        Assert.Null(Catalogue("2.4.0").VersionInForceOf(new ApiName("acme-ledger")));
        var proposed = CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of("acme-payments", "1.0.0"), ApiProtocol.Rest), ApiOwner.Common(),
            new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassedAt, null)), new ProposedShape([])));
        Assert.Null(InternalCatalogue.Of([proposed], PassedAt).VersionInForceOf(api));
    }

    [Fact]
    public void A_version_is_required() =>
        Assert.Throws<ArgumentNullException>(() => Catalogue("2.3.0").HasBeenInForce(null!));

    private static InternalCatalogue Catalogue(string inForce, params VersionComparison[] proposals) =>
        InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", inForce), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt)))], []),
            new CataloguePass(PassedAt, VersionComparisons.Of(proposals)));

    private static VersionComparison Proposal(int number, string proposed, bool merged, string api = "acme-payments")
    {
        var repository = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(api), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(number)),
                new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/" + number), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.2.0"), new ApiVersion(proposed)),
                    new ComparisonPrint(new OperationsPrint("print-2.2.0"), new OperationsPrint("print-" + proposed))),
                new ComparisonFindings(ComparisonState.ProposedAt(PassedAt), ChangedOperations.Of([]))));
        return merged ? comparison.MergedOn(PassedAt.AddHours(1)) : comparison;
    }
}
