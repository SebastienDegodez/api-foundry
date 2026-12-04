package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The response headers an operation declares, by status as the contract writes
 * it ({@code 201}, {@code 4XX}, {@code default}), each name in lower case, as
 * HTTP compares them (E2.9).
 */
public final class DeclaredHeaders {
   private final Map<String, Set<String>> byStatus;

   public DeclaredHeaders(Map<String, List<String>> byStatus) {
      this.byStatus = byStatus.entrySet().stream()
            .collect(Collectors.toUnmodifiableMap(Map.Entry::getKey, status -> status.getValue().stream()
                  .map(DeclaredHeaders::lowered).collect(Collectors.toUnmodifiableSet())));
   }

   public static DeclaredHeaders none() {
      return new DeclaredHeaders(Map.of());
   }

   /** Whether the response of that declared status declares the header. */
   boolean declares(String status, String name) {
      return byStatus.getOrDefault(status, Set.of()).contains(lowered(name));
   }

   private static String lowered(String name) {
      return name.toLowerCase(Locale.ROOT);
   }
}
