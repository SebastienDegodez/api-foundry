using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The follow-ups of a team space's divergences built from its settings and its journal (E2.6, E2.10, §14): the mode of the
/// divergence's API, the rule ignored for its API by a decision, and the decision standing on it. Built from plain values;
/// no port, no Gherkin.
/// </summary>
public sealed class DivergenceFollowUpsTests
{
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity ClaimsApi = ApiIdentity.Of("Claims API", "2.0");

    [Fact]
    public void TheModeOfEachDivergenceIsThatOfItsApi()
    {
        var followUps = new Foundry.Domain.Design.DivergenceFollowUps(Handling(), new DivergenceDecisions([]));

        Assert.Equal(DivergenceMode.PullRequestOnly, followUps.FollowUpOf(Subject(OrderApi)).Mode);
        Assert.Equal(DivergenceMode.AlertAndPullRequest, followUps.FollowUpOf(Subject(ClaimsApi)).Mode);
    }

    [Fact]
    public void ARuleIgnoredForAnApiIgnoresItsDivergencesOfThatApiOnly()
    {
        var status = Subject(OrderApi);
        var decisions = new DivergenceDecisions([Decided(status, DivergenceChoice.RuleIgnored)]);
        var followUps = new Foundry.Domain.Design.DivergenceFollowUps(Handling(), decisions);

        Assert.Equal(RuleTreatment.Ignore, followUps.FollowUpOf(Subject(OrderApi, "PUT /orders")).Treatment);
        Assert.NotEqual(RuleTreatment.Ignore, followUps.FollowUpOf(Subject(ClaimsApi)).Treatment);
    }

    [Fact]
    public void TheDecisionStandingOnADivergenceIsTheLastOneKept()
    {
        var status = Subject(OrderApi);
        var followUps = new Foundry.Domain.Design.DivergenceFollowUps(
            Handling(),
            new DivergenceDecisions([Decided(status, DivergenceChoice.ContractOutdated), Decided(status, DivergenceChoice.RuleIgnored)]));

        Assert.Equal(DivergenceChoice.RuleIgnored, followUps.DecidedOf(status)?.Verdict.Choice);
        Assert.Null(followUps.DecidedOf(Subject(ClaimsApi)));
    }

    private static DivergenceHandling Handling() =>
        new(
            new DivergenceModes(
                DivergenceMode.PullRequestOnly,
                new Dictionary<ApiIdentity, DivergenceMode> { [ClaimsApi] = DivergenceMode.AlertAndPullRequest }),
            DivergencePolicy.Standard());

    private static DivergenceSubject Subject(ApiIdentity api, string operation = "POST /orders") =>
        new(api, new DivergencePoint(
            new OperationKey(operation),
            new DivergenceKey(
                new DivergencePlace("201", new DivergenceField(DivergenceLocation.Body, FieldPath.Of("status"))),
                DivergenceRule.ValueOutsideEnum)));

    private static DivergenceDecided Decided(DivergenceSubject subject, DivergenceChoice choice) =>
        new(new DivergenceVerdict(subject, choice), new DivergenceStamp(new Decider("ines"), DecidedAt));

    private static readonly DateTimeOffset DecidedAt = DateTimeOffset.Parse("2026-12-04T10:00:00Z", CultureInfo.InvariantCulture);
}
