package io.github.qa.foundry.application.traffic.api;

import java.util.Map;
import java.util.Optional;

/**
 * Published language: one exchange of a team space, as plain values: its
 * method, path, query, status, headers and bodies as the sender recorded them
 * (E2.2, E2.7).
 */
public record ObservedExchange(String method, String path, Optional<String> query, int status,
      Map<String, String> requestHeaders, Optional<String> requestBody, Map<String, String> responseHeaders,
      Optional<String> responseBody) {
   public ObservedExchange {
      requestHeaders = Map.copyOf(requestHeaders);
      responseHeaders = Map.copyOf(responseHeaders);
   }
}
