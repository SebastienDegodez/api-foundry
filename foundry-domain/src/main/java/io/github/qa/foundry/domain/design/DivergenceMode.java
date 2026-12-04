package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Optional;

/**
 * How a team, or one of its APIs, follows a divergence up (E2.10, §14): an
 * alert and the pull request on demand, the default; an alert and the pull
 * request with it; or the pull request only, for contracts generated from code.
 */
public enum DivergenceMode {
   ALERT_PULL_REQUEST_ON_DEMAND("alert-pr-on-demand", PullRequestTiming.ON_DEMAND), ALERT_AND_PULL_REQUEST(
         "alert-and-pr", PullRequestTiming.WITH_ALERT), PULL_REQUEST_ONLY("pr-only", PullRequestTiming.ONLY);

   private final String identifier;
   private final PullRequestTiming timing;

   DivergenceMode(String identifier, PullRequestTiming timing) {
      this.identifier = identifier;
      this.timing = timing;
   }

   /**
    * The mode as written in {@code .foundry/config.yaml}:
    * {@code alert-pr-on-demand}.
    */
   public String identifier() {
      return identifier;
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
