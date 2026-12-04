package io.github.qa.foundry.domain.design;

/**
 * A named example of an operation (Microcks pairs its request and its response
 * by this name) and its scalar values.
 */
public record NamedExample(String name, ExampleScalars scalars) {
}
