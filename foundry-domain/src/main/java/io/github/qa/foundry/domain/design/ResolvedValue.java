package io.github.qa.foundry.domain.design;

/** The value a source gives a field, and its origin. */
public record ResolvedValue(ExampleValue value, ValueOrigin origin) {
}
