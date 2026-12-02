package io.github.qa.foundry.domain.design;

/**
 * A designed value as JSON text and the partition it falls in: valid, or
 * invalid (E1.12).
 */
public record PartitionedValue(ExampleValue value, boolean valid) {
}
