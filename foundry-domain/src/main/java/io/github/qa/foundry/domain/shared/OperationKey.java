package io.github.qa.foundry.domain.shared;

/**
 * A REST operation written {@code VERB /path}, as APIExamples v1alpha1 indexes
 * it (PRD §5). Shared kernel.
 */
public record OperationKey(String value) {
}
