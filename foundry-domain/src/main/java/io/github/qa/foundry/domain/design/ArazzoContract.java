package io.github.qa.foundry.domain.design;

/**
 * The contract an existing Arazzo is completed against, as its two readings
 * give it (E3.8): what a workflow step needs of it (operations, named examples,
 * enumerated fields) and the REST contract a new example is designed from.
 */
public record ArazzoContract(WorkflowContract workflow, RestContract rest) {
}
