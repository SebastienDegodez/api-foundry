package io.github.qa.foundry.application.proposal.query;

/** Read Model: the file of an Arazzo workflow, its name and YAML text. */
public record ScenarioWorkflowFile(String name, String content) {
}
