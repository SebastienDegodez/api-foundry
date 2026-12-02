package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples the linked scenarios produce (E1.3): one per row of
 * their {@code Examples} tables.
 */
public final class ScenarioExampleDesigner {
   public ExampleSet design(RestContract contract, ScenarioCoverage coverage, ValueResolution resolution) {
      return new ExampleSet(List.of());
   }
}
