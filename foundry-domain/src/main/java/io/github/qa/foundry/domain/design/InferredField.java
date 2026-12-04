package io.github.qa.foundry.domain.design;

/**
 * A field of a consolidated document as {@code schema.inference v1} inferred it
 * (PRD §8): where it was observed and what.
 */
public record InferredField(SchemaPath at, FieldObservation observation) {
}
