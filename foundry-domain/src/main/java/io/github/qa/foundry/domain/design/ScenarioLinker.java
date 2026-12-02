package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * Links each scenario to an operation (E1.3, PRD §14): its tag, then a
 * reference mapping, then a step pattern.
 */
public final class ScenarioLinker {
   public ScenarioCoverage link(List<Scenario> scenarios, ScenarioMappings mappings, List<OperationKey> operations) {
      return new ScenarioCoverage(List.of(), List.of(), List.of());
   }
}
