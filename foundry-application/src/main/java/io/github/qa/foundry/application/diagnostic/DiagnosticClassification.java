package io.github.qa.foundry.application.diagnostic;

import io.github.qa.foundry.domain.diagnostic.DiagnosticSign;

/** Temporary application entry point for the executable Gherkin probe. */
public final class DiagnosticClassification {
   public int classify(int value) {
      return DiagnosticSign.classify(value);
   }
}
