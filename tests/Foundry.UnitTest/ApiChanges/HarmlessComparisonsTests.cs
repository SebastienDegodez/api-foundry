using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// A merged comparison that breaks nothing, once a more recent one replaces it (FR-301): it is kept beside those that break, so
/// that its change stays told, ten for each API without taking their place; a partner is told of one that breaks alone.
/// </summary>
public sealed class HarmlessComparisonsTests
{
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly DateTimeOffset FirstPass = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);

    [Fact]
    public void One_replaced_is_kept_and_a_partner_is_told_of_the_one_that_breaks_alone()
    {
        var (breaking, harmless, next) = (Merged(0, Breaking()), Merged(1), Comparison(2));

        var kept = VersionComparisons.KeptOf([breaking, harmless, next], VersionComparisons.None);

        Assert.Equal([harmless, breaking], kept.Replaced);
        Assert.Equal([next, breaking], kept.ToldOf(AcmePayments, ServiceEndAnnouncements.None, DateOnly.FromDateTime(FirstPass.UtcDateTime)));
    }

    [Fact]
    public void The_ten_most_recent_are_kept_without_taking_the_place_of_those_that_break()
    {
        var breaking = Enumerable.Range(0, 11).Select(day => Merged(day, Breaking())).ToList();
        var harmless = Enumerable.Range(30, 11).Select(day => Merged(day)).ToList();

        var kept = VersionComparisons.None.Replacing([.. breaking, .. harmless]);

        Assert.Empty(kept);
        Assert.Equal([.. harmless.Skip(1).Reverse(), .. breaking.Skip(1).Reverse()], kept.Replaced);
    }

    private static VersionComparison Merged(int day, params ChangedOperation[] operations) => Comparison(day, operations).MergedOn(FirstPass.AddDays(day).AddMinutes(10));

    private static VersionComparison Comparison(int day, params ChangedOperation[] operations) => new(
        new ComparisonSubject(AcmePayments, new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("in-force"), new OperationsPrint("proposed"))),
            new ComparisonFindings(ComparisonState.ProposedAt(FirstPass.AddDays(day)), ChangedOperations.Of(operations))));

    private static ChangedOperation Breaking() => new(new OperationName(new OperationKey("POST /refunds"), null), new OperationChanges(
    [
        new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "currency"]), new ChangeFacet(new ChangeKind("property"), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking"))),
    ]));
}
