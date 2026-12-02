package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * The team's links from scenarios to operations (section {@code gherkin} of
 * {@code .foundry/mappings.yaml}, PRD §14): scenario references and reusable
 * step patterns, each to an operation, in file order.
 */
public record ScenarioMappings(List<ReferenceMapping> references, List<PatternMapping> patterns) {
   public ScenarioMappings {
      references = List.copyOf(references);
      patterns = List.copyOf(patterns);
   }

   /** A scenario reference linked to an operation. */
   public record ReferenceMapping(ScenarioReference reference, OperationKey operation) {
   }

   /** A reusable step pattern linked to an operation. */
   public record PatternMapping(StepPattern pattern, OperationKey operation) {
   }
}
