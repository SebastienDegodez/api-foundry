package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * The step texts of a scenario: those of the {@code Background} it inherits
 * (the feature's, then its rule's) and its own. Linking a scenario to an
 * operation (E1.3) reads its own steps; a workflow (E3.1) runs them all, the
 * background first.
 */
public record ScenarioSteps(List<String> background, List<String> own) {
   public ScenarioSteps {
      background = List.copyOf(background);
      own = List.copyOf(own);
   }

   /** The steps the scenario runs: the background's, then its own. */
   List<String> run() {
      return Stream.concat(background.stream(), own.stream()).toList();
   }
}
