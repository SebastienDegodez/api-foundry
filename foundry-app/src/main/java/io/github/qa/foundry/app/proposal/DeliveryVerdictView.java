package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;

/**
 * The checks of E1.10 as JSON: whether the proposal may leave, then each check
 * with its code, its name and its findings in the request's language.
 */
public record DeliveryVerdictView(boolean deliverable, List<CheckView> checks) {

   /** A check: its code, its name, its outcome and its findings. */
   public record CheckView(String check, String name, String outcome, List<FindingView> findings) {
   }

   /**
    * A finding: its reason, its file, its detail and its message in the request's
    * language.
    */
   public record FindingView(String reason, String path, String detail, String message) {
   }

   static DeliveryVerdictView of(DeliveryVerdict verdict, Language language) {
      return new DeliveryVerdictView(verdict.deliverable(),
            verdict.checks().stream().map(check -> check(check, language)).toList());
   }

   private static CheckView check(CheckVerdict check, Language language) {
      return new CheckView(check.check(), Messages.text(language, "check." + check.check()), check.outcome(),
            check.findings().stream().map(finding -> finding(finding, language)).toList());
   }

   private static FindingView finding(CheckIssue issue, Language language) {
      return new FindingView(issue.reason(), issue.path(), issue.detail(),
            Messages.text(language, "finding." + issue.reason(), issue.path(), issue.detail()));
   }
}
