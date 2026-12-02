package io.github.qa.foundry.domain.design;

/** One resolved value of an example and where it came from (E1.8). */
public record ValueTrace(ValuePath path, ExampleValue value, ValueOrigin origin) {
}
