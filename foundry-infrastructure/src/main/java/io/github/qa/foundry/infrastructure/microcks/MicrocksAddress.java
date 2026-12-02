package io.github.qa.foundry.infrastructure.microcks;

import java.net.URI;

/**
 * Where Microcks answers: its configured base URL, base path included
 * ({@code https://tools.example/microcks}), followed by the path of an API
 * call. Never {@link URI#resolve(String)} with an absolute path, which would
 * drop that base path.
 */
final class MicrocksAddress {
   private final String base;

   MicrocksAddress(URI microcks) {
      this.base = microcks.toString().replaceAll("/+$", "");
   }

   /** The address of this API path, {@code /api/...}, under the base URL. */
   URI of(String path) {
      return URI.create(base + path);
   }
}
