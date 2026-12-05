package io.github.qa.foundry.application.design.query;

/**
 * Read Model of {@link CheckScenarioFile}: the file's repository path, how many
 * scenarios it holds and how many operations of the contract they link to.
 */
public record ScenarioFileSummary(String path, int scenarios, int linkedOperations) {
}
