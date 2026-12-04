package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.AcceptanceRule;
import java.util.Optional;

/**
 * Whether a team space allows automatic acceptance, and the threshold it relies
 * on (E4.3, E1.13): the rule exists only when the team allows it and writes its
 * threshold validly; a threshold nobody wrote rightly decides nothing.
 */
public record AcceptanceSetting(boolean allowed, ReviewThreshold threshold) {
   /** The setting of a team space that allows nothing: the default. */
   public static final AcceptanceSetting DENIED = new AcceptanceSetting(false, ReviewThreshold.UNSET);

   /**
    * The rule the team writes; none when it allows nothing or its threshold is
    * invalid.
    */
   public Optional<AcceptanceRule> rule() {
      return Optional.of(threshold).filter(written -> allowed && written.valid())
            .map(written -> new AcceptanceRule(written.value()));
   }
}
