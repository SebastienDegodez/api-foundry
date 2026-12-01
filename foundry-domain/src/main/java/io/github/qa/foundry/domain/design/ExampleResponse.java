package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The response of an example: status as text, as APIExamples v1alpha1 requires,
 * media type and optional body.
 */
public record ExampleResponse(String status, String mediaType, Optional<ExampleValue> body) {
}
