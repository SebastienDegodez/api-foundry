package io.github.qa.foundry.application.proposal.api;

import java.util.List;

/**
 * Published record: one check, by its code ({@code api-examples-v1alpha1}), its
 * outcome ({@code passed}, {@code flagged}, {@code failed}) and its findings.
 */
public record CheckVerdict(String check, String outcome, List<CheckIssue> findings) {
   public CheckVerdict {
      findings = List.copyOf(findings);
   }
}
