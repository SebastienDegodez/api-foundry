package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/** What a request or a response carries besides its line: headers and body. */
public record HttpMessage(Headers headers, Optional<MessageBody> body) {
}
