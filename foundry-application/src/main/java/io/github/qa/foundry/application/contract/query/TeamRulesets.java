package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoices;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.domain.contract.RuleChoices;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The ruleset a team space audits with (E1.18): {@code foundry v1} when the
 * team wrote no {@code .foundry/rules/audit.yaml}; otherwise its own,
 * {@code <team space> v<version>}, with the sets it turns on and the levels it
 * sets, read again at each call. Refuses with {@code AuditRulesInvalid} a set,
 * a rule or a level Foundry does not know.
 */
public final class TeamRulesets {
   private final RetrieveAuditRuleChoicesHandler choices;

   public TeamRulesets(RetrieveAuditRuleChoicesHandler choices) {
      this.choices = choices;
   }

   public Ruleset of(TeamSpaceId teamSpaceId) {
      return choices.handle(new RetrieveAuditRuleChoices(teamSpaceId))
            .map(chosen -> Ruleset.of(new RuleIdentity(teamSpaceId.value(), chosen.version()),
                  RuleChoices.of(chosen.sets(), chosen.levels())))
            .orElseGet(Ruleset::foundry);
   }
}
