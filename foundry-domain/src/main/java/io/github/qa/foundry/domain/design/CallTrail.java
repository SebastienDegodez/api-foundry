package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * What a call carries beyond its request and response that a comparison with
 * its contract reads (E2.9): the trace id of its span, none for a HAR call, and
 * the names of its response headers, never their values.
 */
public record CallTrail(Optional<String> trace, List<String> headers) {
   public CallTrail {
      headers = List.copyOf(headers);
   }
}
