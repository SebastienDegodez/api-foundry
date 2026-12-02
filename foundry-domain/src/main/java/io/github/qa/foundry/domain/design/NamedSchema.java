package io.github.qa.foundry.domain.design;

/** A field's name, and the schema its value follows. */
public record NamedSchema(String name, SchemaSpec schema) {
}
