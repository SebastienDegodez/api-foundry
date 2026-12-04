package io.github.qa.foundry.domain.design;

/**
 * What a contract offers an Arazzo workflow (E3.2, E3.4): the source
 * description the workflow names and the operations its steps may call. Built
 * only by the {@code WorkflowContracts} gateway.
 */
public record WorkflowContract(WorkflowSource source, WorkflowOperations operations) {
}
