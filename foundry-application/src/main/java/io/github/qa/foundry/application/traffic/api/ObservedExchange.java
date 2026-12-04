package io.github.qa.foundry.application.traffic.api;

import java.util.Map;
import java.util.Optional;

/**
 * Published language: one exchange of a team space, as plain values: its
 * method, path, query, status, headers and bodies as the sender recorded them
 * (E2.2, E2.7), and the flow it belongs to: the service its Collector named
 * ({@code service.name}) and the host it reached, either unknown (E2.4), and
 * the trace id of its span, unknown for a HAR call (E2.9).
 */
public record ObservedExchange(String method, String path, Optional<String> query, int status,
      Map<String, String> requestHeaders, Optional<String> requestBody, Map<String, String> responseHeaders,
      Optional<String> responseBody, Optional<String> service, Optional<String> host, Optional<String> traceId) {
   public ObservedExchange {
      requestHeaders = Map.copyOf(requestHeaders);
      responseHeaders = Map.copyOf(responseHeaders);
   }
}
