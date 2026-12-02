package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * What an approval would let out: the delivery candidate and the pull request
 * description a person wrote, if any (E1.10).
 */
record DeliveryDraft(DeliveryCandidate candidate, Optional<PullRequestText> description) {
   DeliveryDraft describedAs(PullRequestText text) {
      return new DeliveryDraft(candidate, Optional.of(text));
   }

   /** The candidate without the examples of the rejected items (E1.13). */
   DeliveryCandidate delivering(RejectionFilter filter, List<ReviewItemKey> rejected) {
      return new DeliveryCandidate(candidate.proposed().delivering(filter.withoutRejected(candidate.files(), rejected)),
            candidate.contract());
   }

   ApprovedSnapshot snapshot(RejectionFilter filter, List<ReviewItemKey> rejected) {
      return new ApprovedSnapshot(delivering(filter, rejected).proposed(), description);
   }
}
