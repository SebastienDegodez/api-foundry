package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.AcceptanceRule;
import java.util.Optional;

/**
 * Whether a team space allows automatic acceptance, and the threshold it relies
 * on (E4.3, E1.13): the rule exists only when the team allows it and writes its
 * threshold validly; a threshold nobody wrote rightly decides nothing. Whether
 * it also allows automatic merge counts only while that rule exists.
 */
public record AcceptanceSetting(boolean allowed, ReviewThreshold threshold, boolean mergeAllowed) {
   /** The setting of a team space that allows nothing: the default. */
   public static final AcceptanceSetting DENIED = new AcceptanceSetting(false, ReviewThreshold.UNSET);

   /** A setting that allows no automatic merge. */
   public AcceptanceSetting(boolean allowed, ReviewThreshold threshold) {
      this(allowed, threshold, false);
   }

   /**
    * Whether the team also lets Foundry merge the pull request of a proposal its
    * rule accepted whole (E4.3, E1.13): only while the rule itself exists.
    */
   public boolean allowsMerge() {
      return mergeAllowed && rule().isPresent();
   }

   /**
    * The rule the team writes; none when it allows nothing or its threshold is
    * invalid.
    */
   public Optional<AcceptanceRule> rule() {
      return Optional.of(threshold).filter(written -> allowed && written.valid())
            .map(written -> new AcceptanceRule(written.value()));
   }
}
