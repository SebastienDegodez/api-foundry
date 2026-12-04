package io.github.qa.foundry.domain.traffic;

import java.util.Locale;

/**
 * The name of the host a recorded call reached, or a contract is served at,
 * lower-case and without port: {@code api-pastry.preprod.local} (E2.17).
 */
public record HostName(String value) {
   public HostName {
      value = value.strip().toLowerCase(Locale.ROOT);
      if (value.isEmpty()) {
         throw new IllegalArgumentException("A host name is not blank");
      }
   }
}
