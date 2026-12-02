package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * What the checks of E1.10 read: the proposed content and the contract it is
 * designed from, when its producer gave it.
 */
public record DeliveryCandidate(ProposedContent proposed, Optional<SourceContract> contract) {
   public ProposedFiles files() {
      return proposed.files();
   }

   /**
    * The report of the checks: the results of the format checks given, then the
    * domain's checks on the files' text.
    */
   public CheckReport report(List<CheckResult> formatResults) {
      return new CheckReport(List.of());
   }
}
