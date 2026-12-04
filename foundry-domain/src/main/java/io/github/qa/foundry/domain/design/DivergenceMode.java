package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;

/**
 * How a team, or one of its APIs, follows a divergence up (E2.10, §14): an
 * alert and the pull request on demand, the default; an alert and the pull
 * request with it; or the pull request only, for contracts generated from code.
 */
public enum DivergenceMode {
   ALERT_PR_ON_DEMAND(PullRequestTiming.ON_DEMAND), ALERT_AND_PR(PullRequestTiming.WITH_ALERT), PR_ONLY(
         PullRequestTiming.ONLY);

   private final PullRequestTiming timing;

   DivergenceMode(PullRequestTiming timing) {
      this.timing = timing;
   }

   /** The mode as written: {@code alert-pr-on-demand}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** The mode written so, none for any other text. */
   public static Optional<DivergenceMode> named(String identifier) {
      return Arrays.stream(values()).filter(mode -> mode.identifier().equals(identifier)).findFirst();
   }

   /** When the pull request of a divergence followed this way comes. */
   PullRequestTiming timing() {
      return timing;
   }
}
