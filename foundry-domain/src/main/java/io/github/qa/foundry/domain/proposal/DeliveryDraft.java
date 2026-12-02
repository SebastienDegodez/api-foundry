package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * What an approval would let out: what the submission gave and the pull request
 * text a person wrote, if any (E1.10).
 */
record DeliveryDraft(ProposedDelivery proposed, Optional<PullRequestText> edited) {
   DeliveryDraft describedAs(PullRequestText text) {
      return new DeliveryDraft(proposed, Optional.of(text));
   }

   /**
    * The candidate: the files without the examples of the rejected items (E1.13)
    * and the person's text, or the generated one when nobody edited it.
    */
   DeliveryCandidate candidate(RejectionFilter filter, List<ReviewItemKey> rejected, PullRequestText generated) {
      return proposed.outgoing(filter.withoutRejected(proposed.files(), rejected), edited.orElse(generated));
   }
}
