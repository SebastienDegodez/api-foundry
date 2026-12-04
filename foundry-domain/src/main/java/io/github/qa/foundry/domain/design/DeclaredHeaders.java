package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;

/**
 * The response headers an operation declares, by status (E2.9). Not built yet.
 */
public final class DeclaredHeaders {
   public DeclaredHeaders(Map<String, List<String>> byStatus) {
   }

   public static DeclaredHeaders none() {
      return new DeclaredHeaders(Map.of());
   }
}
