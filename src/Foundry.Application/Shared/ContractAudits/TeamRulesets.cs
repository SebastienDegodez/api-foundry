using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The ruleset a team space audits with (E1.18): the one it composed in its <c>.foundry/rules/audit.yaml</c>, named after
/// the team space and the file's version; « foundry v1 » when it wrote none. Refuses an entry Foundry does not know,
/// naming it. The contract of an imported API is audited with the ruleset of its team, and with « foundry v1 » when
/// no team owns it or several do, so that the private choice of none of them wins; never while its owner is unknown,
/// which is never taken for a common API (EP-001-S03, FR-102).
/// </summary>
public sealed class TeamRulesets(RetrieveAuditRuleChoicesUseCase choices)
{
    public Ruleset Of(TeamSpaceId teamSpaceId) =>
        choices.Retrieve(teamSpaceId) is { } chosen
            ? Ruleset.Of(new RuleIdentity(teamSpaceId.Value, chosen.Version), RuleChoices.Of(chosen.Sets, chosen.Levels))
            : Ruleset.Foundry();

    /// <summary>The ruleset the contract of an API of this owner is audited with; none while its owner is unknown.</summary>
    public Ruleset? Of(ApiOwner owner) => owner.IsUnknown() ? null : owner.Teams is [var team] ? Of(team) : Ruleset.Foundry();
}
