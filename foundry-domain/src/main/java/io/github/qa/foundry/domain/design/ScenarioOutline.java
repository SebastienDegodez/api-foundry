package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What a scenario runs (E1.3): its step texts, and the rows of its
 * {@code Examples} tables.
 */
public record ScenarioOutline(List<String> steps, ScenarioRows rows) {
   public ScenarioOutline {
      steps = List.copyOf(steps);
   }
}
