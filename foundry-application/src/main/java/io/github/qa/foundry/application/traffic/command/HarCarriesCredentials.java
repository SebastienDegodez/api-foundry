package io.github.qa.foundry.application.traffic.command;

import java.util.List;

/**
 * A HAR file carrying a credential its author did not mask (§11 Données,
 * E2.17): refused whole, nothing of it kept; names the headers to mask, never
 * their values.
 */
public final class HarCarriesCredentials extends RuntimeException {
   private final List<String> headers;

   public HarCarriesCredentials(List<String> headers) {
      super("Headers to mask: " + String.join(", ", headers), null, false, false);
      this.headers = List.copyOf(headers);
   }

   public List<String> headers() {
      return headers;
   }
}
