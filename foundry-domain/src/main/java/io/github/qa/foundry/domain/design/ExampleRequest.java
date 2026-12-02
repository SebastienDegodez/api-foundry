package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The request of an example: its parameters and its optional body. */
public record ExampleRequest(ExampleParameters parameters, Optional<ExampleValue> body) {
}
