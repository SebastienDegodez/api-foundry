package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * Published read model: the scenario references ({@code file#name}) and the
 * step patterns of a team space, each with the operation it links to, in file
 * order.
 */
public record MappedScenarios(List<Mapping> references, List<Mapping> patterns) {
   public MappedScenarios {
      references = List.copyOf(references);
      patterns = List.copyOf(patterns);
   }

   /** A source as written and its operation. */
   public record Mapping(String source, OperationKey operation) {
   }
}
