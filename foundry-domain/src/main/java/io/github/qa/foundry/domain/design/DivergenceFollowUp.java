package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What follows a divergence (E2.6, E2.10, §14): its rule's treatment and its
 * API's mode. An ignored divergence raises no alert and no pull request; the
 * others raise an alert unless the mode is « PR only », and their pull request
 * comes as the mode says. Foundry never fails a pipeline: a follow-up is an
 * alert, a pull request proposed, or nothing.
 */
public record DivergenceFollowUp(RuleTreatment treatment, DivergenceMode mode) {
   /** Whether the divergence raises an alert. */
   public boolean alerts() {
      return treatment != RuleTreatment.IGNORE && mode.timing() != PullRequestTiming.ONLY;
   }

   /** When its pull request comes: never for an ignored divergence. */
   public PullRequestTiming pullRequest() {
      return treatment == RuleTreatment.IGNORE ? PullRequestTiming.NONE : mode.timing();
   }

   /**
    * Whether it waits for a person's decision: its treatment requires one and
    * nobody judged it.
    */
   public boolean awaitsDecision(Optional<DivergenceChoice> choice) {
      return treatment == RuleTreatment.REQUIRE_DECISION && choice.isEmpty();
   }

   /**
    * Whether the traffic goes into the contract there: a person judged the
    * contract outdated, or nobody judged it and the mode proposes the pull request
    * without a judgement. Never when it is ignored or its implementation judged
    * suspect.
    */
   public boolean departs(Optional<DivergenceChoice> choice) {
      return pullRequest() != PullRequestTiming.NONE
            && choice.map(DivergenceChoice.CONTRACT_OUTDATED::equals).orElse(pullRequest().presumesOutdated());
   }
}
