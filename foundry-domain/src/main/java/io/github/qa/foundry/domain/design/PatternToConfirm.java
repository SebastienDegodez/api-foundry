package io.github.qa.foundry.domain.design;

/**
 * A pattern still proposed and the number of calls it holds out of the document
 * until a person confirms it (E2.12).
 */
public record PatternToConfirm(TrafficOperation operation, int calls) {
}
