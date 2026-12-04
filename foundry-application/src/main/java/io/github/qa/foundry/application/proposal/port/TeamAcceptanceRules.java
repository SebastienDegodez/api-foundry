package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Gateway: « Does this team space allow Foundry to accept items on its own, and
 * above which threshold? » (E4.3, E1.13). The composition root answers it from
 * Team context's published {@code RetrieveAutomaticAcceptance}: the key
 * {@code autoAccept: true} of the team space's {@code .foundry/config.yaml} and
 * its confidence threshold; deny by default. Evolution rule: additions only;
 * the question and its answer keep their meaning.
 */
@FunctionalInterface
public interface TeamAcceptanceRules {
   /** Every team space allows nothing: for a reader that holds no rule. */
   TeamAcceptanceRules DENIED = teamSpaceId -> AcceptanceSetting.DENIED;

   AcceptanceSetting of(TeamSpaceId teamSpaceId);
}
