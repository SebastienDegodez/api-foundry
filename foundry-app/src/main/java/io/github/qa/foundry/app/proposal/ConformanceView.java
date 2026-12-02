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
   /**
    * One broken constraint: its reason, what the schema allows, where under the
    * value (empty at the value itself) and its message.
    */
   public record Finding(String reason, String detail, String location, String message) {
      static Finding of(ConformanceFinding finding, Language language) {
         return new Finding(finding.reason().code(), finding.detail().allowed().value(),
               finding.detail().location().value(), ConformanceView.message(finding, language));
      }
   }

   /**
    * The message of a finding in the person's language: « outside the enum S, M, L
    * », « champ obligatoire (en email) ».
    */
   public static String message(ConformanceFinding finding, Language language) {
      String text = Messages
            .text(language, "conformance." + finding.reason().code(), finding.detail().allowed().value()).strip();
      String location = finding.detail().location().value();
      return location.isEmpty() ? text : text + " " + Messages.text(language, "conformance.at", location);
   }

   static ConformanceView of(ConformanceFindings findings, Language language) {
      return new ConformanceView(findings.conforms(),
            findings.stream().map(finding -> Finding.of(finding, language)).toList());
   }
}
