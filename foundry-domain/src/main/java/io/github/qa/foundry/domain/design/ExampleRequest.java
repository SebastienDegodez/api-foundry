package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The request of an example: its parameters and its optional body. */
public record ExampleRequest(ExampleParameters parameters, Optional<ExampleValue> body) {
   /** Whether its body sets {@code stream} to {@code true}. */
   boolean asksForStream() {
      return body.flatMap(value -> JsonMembers.of(value.json()).member(RequestSpec.STREAM)).filter("true"::equals)
            .isPresent();
   }
}
