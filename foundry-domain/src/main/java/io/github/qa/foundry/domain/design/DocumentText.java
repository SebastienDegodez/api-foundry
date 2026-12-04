package io.github.qa.foundry.domain.design;

/** A text of a generated document, written as a string whatever it holds. */
public record DocumentText(String value) implements DocumentNode {
}
