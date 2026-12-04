package io.github.qa.foundry.domain.design;

/** A whole number of a generated document, such as a count of calls. */
public record DocumentNumber(long value) implements DocumentNode {
}
