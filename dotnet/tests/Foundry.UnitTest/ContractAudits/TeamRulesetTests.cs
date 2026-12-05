using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports TeamRulesetTest.java: the ruleset a team composes in its audit.yaml (E1.18).</summary>
public sealed class TeamRulesetTests
{
    private static readonly RuleIdentity Payments = new("payments-team", 3);
    private static readonly Site GetClaim = Site.Operation(new OperationKey("GET /claims/{claimId}"));

    private static readonly ContractOutline Contract = new(
        ApiIdentity.Of("Claims API", "0.9"),
        new OutlineBody(
            new OperationOutlines(
            [
                new OperationOutline(
                    Location.Of(GetClaim, 8),
                    new OperationDeclaration(new DeclaredResponses([new DeclaredResponse("200", ResponseBody.None)]), new OperationTraits([OperationTrait.Unsecured]))),
            ]),
            new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    [Fact]
    public void WithoutChoiceTheTeamRulesetIsFoundryAtDefaultLevels()
    {
        var report = Ruleset.Of(Payments, RuleChoices.Of([], new Dictionary<string, string>())).Audit(Contract);

        Assert.Equal("payments-team v3", report.Ruleset.Text());
        Assert.Equal(0, report.Ruleset.Disabled.Count());
        Assert.Equal(["audit.error-responses v1 error"], Citations(report));
    }

    [Fact]
    public void ARuleIsReportedAtTheLevelTheTeamSets()
    {
        var report = Ruleset.Of(Payments, RuleChoices.Of([], new Dictionary<string, string> { ["audit.error-responses"] = "warning" })).Audit(Contract);

        Assert.Equal([1, 0], [report.Findings.Warnings(), report.Findings.Errors()]);
    }

    [Fact]
    public void TheSecuritySetAddsItsRulesAfterFoundrysAtTheirOwnLevels()
    {
        var ruleset = Ruleset.Of(Payments, RuleChoices.Of(["security"], new Dictionary<string, string> { ["security.rate-limits"] = "error" }));

        Assert.Equal(14, ruleset.Rules.Values.Count);
        Assert.Equal(["audit.error-responses v1 error", "security.authentication v1 error"], Citations(ruleset.Audit(Contract)));
        Assert.Equal(RuleSetting.Error, ruleset.Rules.Values[9].Setting);
    }

    [Fact]
    public void ADisabledRuleFindsNothingAndIsCounted()
    {
        var disabled = new Dictionary<string, string> { ["audit.error-responses"] = "disabled", ["security.authentication"] = "disabled" };

        var report = Ruleset.Of(Payments, RuleChoices.Of(["security"], disabled)).Audit(Contract);

        Assert.Empty(Citations(report));
        Assert.Equal(["audit.error-responses v1", "security.authentication v1"], report.Ruleset.Disabled.Values.Select(rule => rule.Text()));
        Assert.Equal(2, report.Ruleset.Disabled.Count());
    }

    [Theory]
    [InlineData("owasp", "audit.naming", "disabled", "owasp")]
    [InlineData("security", "audit.nameing", "disabled", "audit.nameing")]
    [InlineData("security", "audit.naming", "off", "off")]
    [InlineData("", "security.authentication", "error", "security.authentication")]
    public void AnUnknownSetRuleOrSettingIsRefusedNamed(string set, string rule, string setting, string named)
    {
        var refusal = Assert.Throws<AuditRulesInvalidException>(
            () => RuleChoices.Of(set.Length == 0 ? [] : [set], new Dictionary<string, string> { [rule] = setting }));

        Assert.Equal(named, refusal.Entry);
    }

    private static List<string> Citations(AuditReport report) =>
        [.. report.Findings.Citations().Select(citation => citation.Rule.Identity.Text() + " " + citation.Level.Identifier)];
}
