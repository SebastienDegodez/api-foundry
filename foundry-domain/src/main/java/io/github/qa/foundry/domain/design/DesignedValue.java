package io.github.qa.foundry.domain.design;

/** A value an algorithm designs for a field: valid or invalid. */
public record DesignedValue(String caseName, ExampleValue value, boolean valid) {
}
