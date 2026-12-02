package io.github.qa.foundry.domain.design;

/**
 * One property of an object schema: its schema and whether the object requires
 * it.
 */
record PropertySpec(SchemaSpec schema, boolean required) {
}
