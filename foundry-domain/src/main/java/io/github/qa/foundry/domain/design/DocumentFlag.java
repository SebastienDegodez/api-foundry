package io.github.qa.foundry.domain.design;

/** A boolean of a generated document, such as {@code required: true}. */
public record DocumentFlag(boolean value) implements DocumentNode {
}
