package io.github.qa.foundry.app.settings;

import io.github.qa.foundry.infrastructure.microcks.MicrocksHealthEndpoint;
import java.net.URI;
import java.time.Duration;
import java.util.Optional;

/**
 * The Microcks of the instance as zone 6 of the Settings screen shows it (PRD
 * §19, NFR-003): none configured; configured and answering or not, by the same
 * check as the wellness probe; or configured with an address Foundry cannot
 * ask, whose state is unknown ({@code reachable} null), never a server error.
 */
final class MicrocksProbe {
   private final Optional<String> url;
   private final String serviceAccount;
   private final Optional<MicrocksHealthEndpoint> health;

   MicrocksProbe(Optional<String> url, String serviceAccount, Duration timeout) {
      this.url = url;
      this.serviceAccount = serviceAccount;
      this.health = url.flatMap(address -> endpoint(address, timeout));
   }

   MicrocksConnection connection() {
      if (url.isEmpty()) {
         return new MicrocksConnection(false, null, null, false);
      }
      return new MicrocksConnection(true, url.get(), serviceAccount,
            health.map(MicrocksHealthEndpoint::answers).orElse(null));
   }

   private static Optional<MicrocksHealthEndpoint> endpoint(String address, Duration timeout) {
      try {
         return Optional.of(new MicrocksHealthEndpoint(URI.create(address), timeout));
      } catch (RuntimeException notAnAddress) {
         return Optional.empty();
      }
   }

   /**
    * The Microcks of the instance as JSON: whether one is configured, its address,
    * the service account Foundry reads it with, whether it answers (null when its
    * address cannot be asked).
    */
   record MicrocksConnection(boolean configured, String url, String serviceAccount, Boolean reachable) {
   }
}
