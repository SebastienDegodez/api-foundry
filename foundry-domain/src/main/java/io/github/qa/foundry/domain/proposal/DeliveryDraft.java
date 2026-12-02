package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * What an approval would let out: the delivery candidate and the pull request
 * description a person wrote, if any (E1.10).
 */
record DeliveryDraft(DeliveryCandidate candidate, Optional<PullRequestText> description) {
   DeliveryDraft describedAs(PullRequestText text) {
      return new DeliveryDraft(candidate, Optional.of(text));
   }

   ApprovedSnapshot snapshot() {
      return new ApprovedSnapshot(candidate.proposed(), description);
   }
}
