package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * What the checks of E1.10 read: what would leave Foundry and the contract it
 * is designed from, when its producer gave it.
 */
public record DeliveryCandidate(DeliveryContent content, Optional<SourceContract> contract) {
   public ProposedFiles files() {
      return content.files();
   }

   /**
    * The proposed content that would leave: subject, files and coverage report.
    */
   public ProposedContent proposed() {
      return content.content();
   }

   /**
    * The content that would leave, once the checks found no failure in it (P-I5):
    * for a pipeline generation, which freezes nothing (E1.6). Refused with
    * {@link DeliveryBlocked} while a check fails; a flag does not block.
    */
   public DeliveryContent checkedWith(DeliveryChecks checks) {
      checks.check(this).requireDeliverable(this);
      return content;
   }

   /**
    * The content that would leave, its contract being Foundry's own text that
    * leaves whole (a contract consolidated from traffic): once the checks, its
    * contract read for secrets too, found no failure in it (P-I5).
    */
   public DeliveryContent checkedWholeWith(DeliveryChecks checks) {
      checks.check(this).readingItsContract().requireDeliverable(this);
      return content;
   }

   /**
    * The report of the checks on this candidate: the results of the format checks
    * given (OpenAPI, APIExamples schema, operation keys), then the domain's checks
    * on the text of the files and of the pull request (secrets, AI files).
    */
   public CheckReport report(List<CheckResult> formatResults) {
      return new CheckReport(this,
            new CheckResults(Stream.concat(formatResults.stream(), ContentChecks.of(content).stream()).toList()));
   }
}
