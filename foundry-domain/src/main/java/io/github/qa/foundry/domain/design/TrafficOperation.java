package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.Set;

/**
 * An operation of a consolidated document: the method of its calls and the
 * pattern their path takes ({@code GET /orders/{orderId}}).
 */
public record TrafficOperation(String method, PathPattern pattern) {
   private static final Set<String> METHODS = Set.of("GET", "PUT", "POST", "DELETE", "OPTIONS", "HEAD", "PATCH",
         "TRACE");

   public TrafficOperation {
      method = method.toUpperCase(Locale.ROOT);
   }

   String key() {
      return method + " " + pattern.text();
   }

   /** Whether OpenAPI names its method. */
   boolean described() {
      return METHODS.contains(method);
   }
}
