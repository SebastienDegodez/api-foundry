package io.github.qa.foundry.domain.design;

/**
 * What the success response of an operation declares: the enumerated properties
 * of its body and its {@code links}.
 */
public record AnswerTerms(EnumeratedFields fields, ContractLinks links) {
}
