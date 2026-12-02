package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;

/**
 * What the contract says of an edited value, as JSON (E5.5): whether it
 * conforms and each broken constraint with its reason code, its detail and its
 * message in the person's language (« outside the enum S, M, L »).
 */
public record ConformanceView(boolean conforms, List<Finding> findings) {
   /** One broken constraint. */
   public record Finding(String reason, String detail, String message) {
      static Finding of(ConformanceFinding finding, Language language) {
         String reason = finding.reason().code();
         String detail = finding.detail().value();
         return new Finding(reason, detail, Messages.text(language, "conformance." + reason, detail).strip());
      }
   }

   static ConformanceView of(ConformanceFindings findings, Language language) {
      return new ConformanceView(findings.conforms(),
            findings.stream().map(finding -> Finding.of(finding, language)).toList());
   }
}
