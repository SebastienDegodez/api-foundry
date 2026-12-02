package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** What a response carries: its media type and its optional body. */
public record Payload(MediaType mediaType, Optional<ExampleValue> body) {
}
