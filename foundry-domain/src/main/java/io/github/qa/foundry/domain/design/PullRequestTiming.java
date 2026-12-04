package io.github.qa.foundry.domain.design;

import java.util.Locale;

/**
 * When the pull request of a divergence comes (E2.10): none for an ignored one;
 * on demand, once a person judged the contract outdated; with its alert; or
 * alone, without alert. A person always opens it from its preview (principle
 * 1).
 */
public enum PullRequestTiming {
   NONE, ON_DEMAND, WITH_ALERT, ONLY;

   /** The timing as written: {@code on-demand}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** Whether the pull request comes without waiting for a person's judgement. */
   boolean presumesOutdated() {
      return this == WITH_ALERT || this == ONLY;
   }
}
