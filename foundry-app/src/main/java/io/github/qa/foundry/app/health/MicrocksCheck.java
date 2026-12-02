package io.github.qa.foundry.app.health;

import io.github.qa.foundry.infrastructure.microcks.MicrocksHealthEndpoint;
import jakarta.enterprise.context.ApplicationScoped;
import java.net.URI;
import java.time.Duration;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.eclipse.microprofile.health.HealthCheck;
import org.eclipse.microprofile.health.HealthCheckResponse;
import org.eclipse.microprofile.health.HealthCheckResponseBuilder;
import io.smallrye.health.api.Wellness;

/**
 * Wellness: reports whether Microcks answers. Kubernetes probes never read
 * wellness, so a Microcks outage is reported without taking Foundry out of
 * service (NFR-003, PRD §11 Innocuité).
 */
@Wellness
@ApplicationScoped
public class MicrocksCheck implements HealthCheck {
   private final Optional<String> url;
   private final Optional<MicrocksHealthEndpoint> microcks;

   MicrocksCheck(@ConfigProperty(name = "foundry.microcks.url") Optional<String> url,
         @ConfigProperty(name = "foundry.microcks.timeout", defaultValue = "2s") Duration timeout) {
      this.url = url;
      this.microcks = url.map(URI::create).map(microcks -> new MicrocksHealthEndpoint(microcks, timeout));
   }

   @Override
   public HealthCheckResponse call() {
      HealthCheckResponseBuilder check = HealthCheckResponse.named("microcks");
      if (microcks.isEmpty()) {
         return check.up().withData("configured", false).build();
      }
      check.withData("url", url.get());
      if (microcks.get().answers()) {
         return check.up().build();
      }
      return check.down().withData("reason", "unreachable").build();
   }
}
