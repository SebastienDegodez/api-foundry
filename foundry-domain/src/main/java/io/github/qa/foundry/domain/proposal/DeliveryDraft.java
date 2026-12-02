package io.github.qa.foundry.domain.proposal;

import java.util.function.Supplier;
import java.util.function.UnaryOperator;
import java.util.List;
import java.util.Optional;

/**
 * What an approval would let out: what the submission gave and the pull request
 * text a person wrote, if any (E1.10).
 */
record DeliveryDraft(ProposedDelivery proposed, Optional<PullRequestText> edited) {
   /** The same draft, its files rewritten (P-I8). */
   DeliveryDraft corrected(UnaryOperator<ProposedFiles> rewrite) {
      return new DeliveryDraft(proposed.delivering(rewrite.apply(proposed.files())), edited);
   }

   DeliveryDraft describedAs(PullRequestText text) {
      return new DeliveryDraft(proposed, Optional.of(text));
   }

   /**
    * The candidate: the files without the examples of the rejected items (E1.13)
    * and the person's text, or the generated one, written only when nobody edited
    * it.
    */
   DeliveryCandidate candidate(RejectionFilter filter, List<ReviewItemKey> rejected,
         Supplier<PullRequestText> generated) {
      return proposed.outgoing(filter.withoutRejected(proposed.files(), rejected), edited.orElseGet(generated));
   }
}
