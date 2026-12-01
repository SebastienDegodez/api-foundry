package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;

/**
 * The request of an example: its parameters by name, in contract order, and its
 * optional body.
 */
public record ExampleRequest(Map<String, ExampleValue> parameters, Optional<ExampleValue> body) {
}
