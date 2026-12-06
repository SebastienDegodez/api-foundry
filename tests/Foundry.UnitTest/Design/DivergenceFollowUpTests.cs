using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The follow-up of a divergence by the team's mode and rules and the decisions of its journal (E2.6, E2.10, §14):
/// alert, pull request, decision awaited, and whether the traffic goes into the contract. Port of
/// DivergenceFollowUpTest.java.
/// </summary>
public sealed class DivergenceFollowUpTests
{
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity ClaimsApi = ApiIdentity.Of("Claims API", "2.0");

    [Fact]
    public void TheDefaultModeAlertsAndWaitsForAPersonToJudgeTheContractOutdated()
    {
        var followUp = new DivergenceFollowUp(RuleTreatment.RequireDecision, DivergenceMode.AlertPullRequestOnDemand);

        Assert.True(followUp.Alerts());
        Assert.Equal(PullRequestTiming.OnDemand, followUp.PullRequest());
        Assert.True(followUp.AwaitsDecision(null));
        Assert.False(followUp.AwaitsDecision(DivergenceChoice.ImplementationSuspect));
        Assert.False(followUp.Departs(null));
        Assert.True(followUp.Departs(DivergenceChoice.ContractOutdated));
        Assert.False(followUp.Departs(DivergenceChoice.ImplementationSuspect));
    }

    [Fact]
    public void AlertAndPrAndPrOnlyLetTheTrafficIntoTheContractWithoutAJudgement()
    {
        var withAlert = new DivergenceFollowUp(RuleTreatment.Signal, DivergenceMode.AlertAndPullRequest);
        var only = new DivergenceFollowUp(RuleTreatment.Signal, DivergenceMode.PullRequestOnly);

        Assert.True(withAlert.Alerts());
        Assert.Equal(PullRequestTiming.WithAlert, withAlert.PullRequest());
        Assert.True(withAlert.Departs(null));
        Assert.False(withAlert.AwaitsDecision(null));
        Assert.False(only.Alerts());
        Assert.Equal(PullRequestTiming.Only, only.PullRequest());
        Assert.True(only.Departs(null));
        Assert.False(only.Departs(DivergenceChoice.ImplementationSuspect));
    }

    [Fact]
    public void AnIgnoredDivergenceRaisesNothing()
    {
        var ignored = new DivergenceFollowUp(RuleTreatment.Ignore, DivergenceMode.PullRequestOnly);

        Assert.False(ignored.Alerts());
        Assert.Equal(PullRequestTiming.None, ignored.PullRequest());
        Assert.False(ignored.Departs(null));
        Assert.False(ignored.Departs(DivergenceChoice.ContractOutdated));
        Assert.False(ignored.AwaitsDecision(null));
        Assert.False(new DivergenceFollowUp(RuleTreatment.Ignore, DivergenceMode.AlertAndPullRequest).Alerts());
    }

    [Fact]
    public void TheLastChoiceOnADivergenceStandsAndARuleIgnoredForAnApiIgnoresItsOtherDivergences()
    {
        var status = Subject(OrderApi, "POST /orders", "201", DivergenceRule.ValueOutsideEnum);
        var other = Subject(OrderApi, "PUT /orders", "200", DivergenceRule.ValueOutsideEnum);
        var claims = Subject(ClaimsApi, "POST /orders", "201", DivergenceRule.ValueOutsideEnum);
        var email = Subject(OrderApi, "POST /orders", "request", DivergenceRule.RequiredFieldAbsent);
        var ignored = new DivergenceDecisions([Decided(status, DivergenceChoice.ContractOutdated), Decided(status, DivergenceChoice.RuleIgnored)]);

        Assert.Equal(DivergenceChoice.RuleIgnored, ignored.On(status)?.Verdict.Choice);
        Assert.True(ignored.IgnoresRuleOf(other));
        Assert.False(ignored.IgnoresRuleOf(claims));
        Assert.False(ignored.IgnoresRuleOf(email));
        Assert.True(ignored.Repeats(new DivergenceVerdict(status, DivergenceChoice.RuleIgnored)));
        Assert.False(ignored.Repeats(new DivergenceVerdict(status, DivergenceChoice.ContractOutdated)));
        Assert.False(ignored.Repeats(new DivergenceVerdict(other, DivergenceChoice.RuleIgnored)));

        var decidedAgain = new DivergenceDecisions([Decided(status, DivergenceChoice.RuleIgnored), Decided(status, DivergenceChoice.ContractOutdated)]);
        Assert.False(decidedAgain.IgnoresRuleOf(other));
    }

    [Fact]
    public void TheFollowUpTakesTheTreatmentOfTheRuleAndTheModeOfTheApi()
    {
        var status = Subject(OrderApi, "POST /orders", "201", DivergenceRule.ValueOutsideEnum);
        var header = Subject(OrderApi, "POST /orders", "201", DivergenceRule.HeaderNotDeclared);
        var handling = new DivergenceHandling(
            new DivergenceModes(DivergenceMode.AlertPullRequestOnDemand, new Dictionary<ApiIdentity, DivergenceMode> { [OrderApi] = DivergenceMode.PullRequestOnly }),
            new DivergencePolicy(
                new RuleTreatments(new Dictionary<DivergenceRule, RuleTreatment> { [DivergenceRule.HeaderNotDeclared] = RuleTreatment.Ignore }),
                ContractUpdateMode.DocumentedOnly));
        var none = new DivergenceDecisions([]);

        Assert.Equal(new DivergenceFollowUp(RuleTreatment.RequireDecision, DivergenceMode.PullRequestOnly), none.FollowUp(status, handling));
        Assert.Equal(new DivergenceFollowUp(RuleTreatment.Ignore, DivergenceMode.PullRequestOnly), none.FollowUp(header, handling));
        Assert.Equal(
            new DivergenceFollowUp(RuleTreatment.Ignore, DivergenceMode.PullRequestOnly),
            new DivergenceDecisions([Decided(status, DivergenceChoice.RuleIgnored)]).FollowUp(status, handling));
        Assert.Equal(RuleTreatment.Signal, RuleTreatments.Standard().Of(DivergenceRule.StatusNotDeclared));
    }

    /// <summary>§14: the three modes as <c>.foundry/config.yaml</c> writes them, none for any other text.</summary>
    [Fact]
    public void EachModeIsNamedAsTheTeamWritesIt()
    {
        Assert.Equal(["alert-pr-on-demand", "alert-and-pr", "pr-only"], Enum.GetValues<DivergenceMode>().Select(mode => mode.Identifier()));
        Assert.Equal(DivergenceMode.PullRequestOnly, DivergenceModeExtensions.Named("pr-only"));
        Assert.Null(DivergenceModeExtensions.Named("PR_ONLY"));
    }

    private static DivergenceSubject Subject(ApiIdentity api, string operation, string part, DivergenceRule rule) =>
        new(api, new DivergencePoint(new OperationKey(operation), new DivergenceKey(
            new DivergencePlace(part, new DivergenceField(DivergenceLocation.Body, FieldPath.Of("status"))), rule)));

    private static DivergenceDecided Decided(DivergenceSubject subject, DivergenceChoice choice) =>
        new(new DivergenceVerdict(subject, choice), new DivergenceStamp(new Decider("ines"), DateTimeOffset.Parse("2026-12-04T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture)));
}
