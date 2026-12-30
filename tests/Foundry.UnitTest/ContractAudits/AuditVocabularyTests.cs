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

    [Fact]
    public void TheFindingsOfOneContractAreFollowedByTypeSecurityFirst()
    {
        var findings = new Findings([Found(RuleFamily.Naming, RuleLevel.Warning), Found(RuleFamily.Security, RuleLevel.Error), Found(RuleFamily.Validity, RuleLevel.Error)]);

        Assert.Equal([("security", 1, 0), ("design", 1, 1)], findings.ByType().Select(tally => (tally.Type.Identifier, tally.Findings.Errors(), tally.Findings.Warnings())));
        Assert.Empty(new Findings([]).ByType());
        Assert.All([RuleFamily.Validity, RuleFamily.ErrorResponses, RuleFamily.Examples, RuleFamily.Naming], family => Assert.Equal(FindingType.Design, family.Type));
    }

    private static Finding Found(RuleFamily family, RuleLevel level) =>
        new(new RuleCitation(new RuleDescriptor(new RuleIdentity("audit.rule", 1), family), level), new Observation(new FindingArguments([]), new Locations([Location.Of(PostOrders, 1)])));
}
