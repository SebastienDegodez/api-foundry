package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One entry of the section {@code gherkin} of {@code .foundry/mappings.yaml}:
 * its source as written (a scenario reference {@code file#name} or a step
 * pattern) and the operation it links to (E1.3, PRD §14).
 */
public record GherkinMapping(String source, OperationKey operation) {
   public GherkinMapping {
      if (source == null || source.isBlank()) {
         throw new IllegalArgumentException("A Gherkin mapping has a source");
      }
      if (operation == null) {
         throw new IllegalArgumentException("A Gherkin mapping has an operation");
      }
   }
}
