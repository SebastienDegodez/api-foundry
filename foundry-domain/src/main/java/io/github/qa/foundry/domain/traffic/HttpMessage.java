package io.github.qa.foundry.domain.traffic;

import java.util.Optional;
import java.util.stream.Stream;

/** What a request or a response carries besides its line: headers and body. */
public record HttpMessage(Headers headers, Optional<MessageBody> body) {
   Stream<String> exposedCredentials() {
      return headers.exposedCredentials();
   }

   HttpMessage withoutCredentials() {
      return new HttpMessage(headers.withoutCredentials(), body);
   }
}
