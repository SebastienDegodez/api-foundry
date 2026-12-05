package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.design.query.ScenarioFileSummary;

/**
 * A feature file checked at step 2 of Generate as JSON: its path, its scenarios
 * and the operations of the contract they link to.
 */
public record ScenarioFileView(String path, int scenarios, int linkedOperations) {
   static ScenarioFileView of(ScenarioFileSummary summary) {
      return new ScenarioFileView(summary.path(), summary.scenarios(), summary.linkedOperations());
   }
}
