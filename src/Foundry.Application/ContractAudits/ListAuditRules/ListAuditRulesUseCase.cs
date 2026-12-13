using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>Lists the rules a team space audits with, each at its setting, and the ruleset that holds them (E1.18).</summary>
public sealed class ListAuditRulesUseCase(IAuditRuleChoices choices)
{
    public AuditRuleListViewModel List(TeamSpaceId teamSpaceId)
    {
        var ruleset = choices.Of(teamSpaceId).RulesetOf(teamSpaceId);
        return new AuditRuleListViewModel(ruleset.Identity.Text(), [.. ruleset.Rules.Values.Select(Row)]);
    }

    private static AuditRuleRowViewModel Row(SettledRule settled)
    {
        var identity = settled.Rule.Descriptor.Identity;
        return new AuditRuleRowViewModel(identity.Id, identity.Version, settled.Rule.Descriptor.Family.Identifier, settled.Setting.Identifier, settled.Rule.Category?.Identifier ?? string.Empty);
    }
}
