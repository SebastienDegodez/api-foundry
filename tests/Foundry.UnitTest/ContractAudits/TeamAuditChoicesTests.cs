using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Which ruleset a team space, or the owner of an API, audits with (E1.18, FR-102).</summary>
public sealed class TeamAuditChoicesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    [Fact]
    public void ATeamThatWroteNoChoicesAuditsWithFoundryV1()
    {
        Assert.Equal("foundry v1", TeamAuditChoices.None().RulesetOf(Payments).Identity.Text());
    }

    [Fact]
    public void AWrittenChoiceNamesTheRulesetAfterTheTeamAndItsVersion()
    {
        var choices = TeamAuditChoices.Written(3, [], new Dictionary<string, string>());

        Assert.Equal("payments-team v3", choices.RulesetOf(Payments).Identity.Text());
    }

    [Fact]
    public void AWrittenUnknownEntryIsRefusedOnlyWhenTheRulesetIsAsked()
    {
        var choices = TeamAuditChoices.Written(3, ["no-such-set"], new Dictionary<string, string>());

        Assert.Throws<AuditRulesInvalidException>(() => choices.RulesetOf(Payments));
    }

    [Fact]
    public void AWrittenVersionBelowOneIsRefusedOnlyWhenTheRulesetIsAsked()
    {
        var choices = TeamAuditChoices.Written(0, [], new Dictionary<string, string>());

        Assert.Throws<ArgumentOutOfRangeException>(() => choices.RulesetOf(Payments));
    }

    [Fact]
    public void AnAPIOfOneTeamIsAuditedWithThatTeamsChoices()
    {
        var owner = ApiOwner.Of([Payments]);
        var read = new List<TeamSpaceId>();

        var ruleset = TeamAuditChoices.RulesetOfOwner(owner, team =>
        {
            read.Add(team);
            return TeamAuditChoices.Written(3, [], new Dictionary<string, string>());
        });

        Assert.Equal("payments-team v3", ruleset.Identity.Text());
        Assert.Equal([Payments], read);
    }

    [Fact]
    public void AnAPIOfSeveralTeamsOrOfNoneIsAuditedWithFoundryV1WithoutReadingAnyChoice()
    {
        var read = new List<TeamSpaceId>();
        TeamAuditChoices Read(TeamSpaceId team)
        {
            read.Add(team);
            return TeamAuditChoices.Written(3, [], new Dictionary<string, string>());
        }

        var shared = TeamAuditChoices.RulesetOfOwner(ApiOwner.Of([Payments, Claims]), Read);
        var common = TeamAuditChoices.RulesetOfOwner(ApiOwner.Common(), Read);

        Assert.Equal(["foundry v1", "foundry v1"], [shared.Identity.Text(), common.Identity.Text()]);
        Assert.Empty(read);
    }
}
