package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * Gateway of the checks of E1.10, given to {@code approve}: « What do the
 * checks find in this candidate? » It answers the candidate's own report
 * ({@link DeliveryCandidate#report}). The format checks are an adapter's
 * (infrastructure.checks); the text checks, the domain's.
 */
@FunctionalInterface
public interface DeliveryChecks {
   CheckReport check(DeliveryCandidate candidate);

   /**
    * The report of each candidate, in order, checked together: an adapter reads
    * what they share (their contract) once.
    */
   default List<CheckReport> checkEach(List<DeliveryCandidate> candidates) {
      return candidates.stream().map(this::check).toList();
   }
}
