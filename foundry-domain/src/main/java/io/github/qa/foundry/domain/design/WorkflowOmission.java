package io.github.qa.foundry.domain.design;

/**
 * What was not read, by kind ({@code scenario}, {@code pattern},
 * {@code match}), and how many.
 */
public record WorkflowOmission(String kind, int count) {
}
