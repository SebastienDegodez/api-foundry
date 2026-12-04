package io.github.qa.foundry.domain.design;

/**
 * A declared parameter of a step and the earlier step's output that feeds it.
 */
public record ChainedInput(DeclaredParameter parameter, LinkedOutput output) {
}
