package io.github.qa.foundry.domain.design;

/** An operation of the contract and the named example a step takes from it. */
public record ChosenExample(WorkflowOperation operation, NamedExample example) {
}
