package io.github.qa.foundry.domain.design;

/**
 * What a schema defines besides the values it declares: its structure, a type
 * and members, and the constraints on its values.
 */
public record SchemaDefinition(SchemaStructure structure, SchemaConstraints constraints) {
}
