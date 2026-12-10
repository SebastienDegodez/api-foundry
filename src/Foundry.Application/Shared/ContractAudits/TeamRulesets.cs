using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The ruleset a team space audits with (E1.18): the one it composed in its <c>.foundry/rules/audit.yaml</c>, named after
/// the team space and the file's version; « foundry v1 » when it wrote none. Refuses an entry Foundry does not know,
/// naming it.
/// </summary>
public sealed class TeamRulesets(RetrieveAuditRuleChoicesUseCase choices)
{
    public Ruleset Of(TeamSpaceId teamSpaceId) =>
        choices.Retrieve(teamSpaceId) is { } chosen
            ? Ruleset.Of(new RuleIdentity(teamSpaceId.Value, chosen.Version), RuleChoices.Of(chosen.Sets, chosen.Levels))
            : Ruleset.Foundry();
}
