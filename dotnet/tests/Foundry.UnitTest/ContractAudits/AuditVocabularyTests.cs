using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.ContractAudits.ContractFixtures;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>The words a report, a setting file and a source are written with (E1.9, E1.18), and what a name, an identity or a status refuses.</summary>
public sealed class AuditVocabularyTests
{
    private static readonly string[] WrittenSettings = ["error", "warning", "disabled", "off"];
    private static readonly string[] WrittenGroups = ["foundry", "security", "owasp"];

    [Fact]
    public void TheFoundryRulesetCitesItsFourRulesByTheirFamily()
    {
        var ruleset = Ruleset.Foundry();

        Assert.Equal("foundry v1", ruleset.Identity.Text());
        Assert.Equal(
            ["audit.references v1 validity error", "audit.error-responses v1 error-responses error", "audit.examples v1 examples warning", "audit.naming v1 naming warning"],
            RuleGroup.Foundry.Rules().Select(rule => rule.Descriptor.Identity.Text() + " " + rule.Descriptor.Family.Identifier + " " + rule.Level.Identifier));
    }

    [Fact]
    public void ASettingIsWrittenAsItsLevelOrDisabledAndAGroupAsItsName()
    {
        Assert.Equal(["error", "warning", "disabled"], new[] { RuleSetting.Error, RuleSetting.Warning, RuleSetting.Disabled }.Select(setting => setting.Identifier));
        Assert.Equal(new RuleSetting?[] { RuleSetting.Error, RuleSetting.Warning, RuleSetting.Disabled, null }, WrittenSettings.Select(RuleSetting.Named));
        Assert.Equal(["foundry", "security"], RuleGroup.All.Select(group => group.Identifier));
        Assert.Equal(new RuleGroup?[] { RuleGroup.Foundry, RuleGroup.Security, null }, WrittenGroups.Select(RuleGroup.Named));
        Assert.Equal([RuleSetting.Error, RuleSetting.Warning], [RuleSetting.Of(RuleLevel.Error), RuleSetting.Of(RuleLevel.Warning)]);
    }

    [Fact]
    public void ASourceIsWrittenInLowerCaseAndReadWhateverItsCase()
    {
        Assert.Equal(["microcks", "git", "file"], new[] { SourceKind.Microcks, SourceKind.Git, SourceKind.File }.Select(source => source.Identifier));
        Assert.Equal(SourceKind.Git, SourceKind.Named("GIT"));
        Assert.Equal(["operation", "component"], new[] { SiteKind.Operation, SiteKind.Component }.Select(kind => kind.Identifier));
        Assert.ThrowsAny<Exception>(() => SourceKind.Named("svn"));
    }

    [Fact]
    public void TheCompatibilityOfAProposalIsWrittenWithItsVersionBump()
    {
        Assert.Equal(
            ["unchanged patch", "compatible minor", "risky minor", "breaking major"],
            new[] { Compatibility.Unchanged, Compatibility.Compatible, Compatibility.Risky, Compatibility.Breaking }
                .Select(compatibility => compatibility.Identifier + " " + compatibility.Bump.ToString().ToLowerInvariant()));
        Assert.Equal("diff.classifier v1", CompatibilityClassifier.Algorithm.Text());
        Assert.Equal(ChangeVerdict.Breaking, ChangeVerdict.Risky.Worst(ChangeVerdict.Breaking));
        Assert.Equal(ChangeVerdict.Breaking, ChangeVerdict.Breaking.Worst(ChangeVerdict.Compatible));
    }

    [Fact]
    public void ANameAnIdentityAndAStatusAreNeverBlank()
    {
        Assert.Throws<ArgumentException>(() => new Site(" ", SiteKind.Component));
        Assert.Throws<ArgumentException>(() => new PropertyName(" ", Location.Of(PostOrders, 1)));
        Assert.Throws<ArgumentException>(() => new DeclaredResponse(" ", ResponseBody.None));
        Assert.Throws<ArgumentException>(() => new RuleIdentity(" ", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RuleIdentity("foundry", 0));
        Assert.Equal("foundry v1", new RuleIdentity("foundry", 1).Text());
    }

    [Fact]
    public void ThePropertiesOfAnOperationAreKeptInTheOrderOfTheirTraits()
    {
        Assert.Equal(
            [OperationTrait.Unsecured, OperationTrait.NumericIdentifier, OperationTrait.ChangesState],
            new OperationTraits([OperationTrait.ChangesState, OperationTrait.Unsecured, OperationTrait.NumericIdentifier, OperationTrait.Unsecured]).Values);
    }
}
