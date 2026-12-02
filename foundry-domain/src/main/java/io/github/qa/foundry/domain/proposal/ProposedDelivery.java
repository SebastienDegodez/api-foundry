package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * What a submission gives for delivery: the proposed content and the contract
 * it is designed from, when its producer gave it (E1.10).
 */
public record ProposedDelivery(ProposedContent proposed, Optional<SourceContract> contract) {
   public ProposedFiles files() {
      return proposed.files();
   }

   /** The same delivery with these files in place of its own (P-I8). */
   ProposedDelivery delivering(ProposedFiles files) {
      return new ProposedDelivery(proposed.delivering(files), contract);
   }

   /**
    * What would leave: these files, with this pull request text, and the contract
    * to check them against.
    */
   DeliveryCandidate outgoing(ProposedFiles delivered, PullRequestText description) {
      return new DeliveryCandidate(new DeliveryContent(proposed.delivering(delivered), description), contract);
   }
}
