package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The response of an example: status as text, as APIExamples v1alpha1 requires,
 * and its payload when the response declares a content.
 */
public record ExampleResponse(String status, Optional<Payload> payload) {
}
