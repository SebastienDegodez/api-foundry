package io.github.qa.foundry.cli;

import java.net.URI;
import java.net.URISyntaxException;
import java.util.Set;

/**
 * An address option ({@code --review-page-url}, {@code --microcks-url}),
 * checked before anything is read: an absolute {@code http} or {@code https}
 * address with a host, else a usage error naming the option.
 */
final class HttpAddress {
   private static final Set<String> SCHEMES = Set.of("http", "https");

   private HttpAddress() {
   }

   static URI of(String option, String value) {
      URI address = parsed(option, value);
      if (!SCHEMES.contains(String.valueOf(address.getScheme())) || address.getHost() == null) {
         throw new UsageRefused("usage.address", option, value);
      }
      return address;
   }

   private static URI parsed(String option, String value) {
      try {
         return new URI(value);
      } catch (URISyntaxException invalid) {
         throw new UsageRefused("usage.address", option, value);
      }
   }
}
