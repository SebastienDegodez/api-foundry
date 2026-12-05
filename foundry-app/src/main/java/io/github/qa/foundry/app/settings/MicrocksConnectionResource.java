package io.github.qa.foundry.app.settings;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.infrastructure.microcks.MicrocksHealthEndpoint;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.time.Duration;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Zone 6 of the Settings screen (PRD §19, NFR-003): the Microcks Foundry reads,
 * the instance's one ({@code foundry.microcks.url}) whatever the team space,
 * with its read-only service account and whether it answers within
 * {@code foundry.microcks.timeout}, by the same check as the wellness probe. A
 * team folder never redirects it (§11 Isolation). Asked apart from the other
 * settings, so that a Microcks that does not answer holds nothing back; an
 * unreachable Microcks is a state, never a refusal.
 */
@Path("/api/microcks/connection")
@Produces(MediaType.APPLICATION_JSON)
public class MicrocksConnectionResource {
   private final Optional<String> url;
   private final String serviceAccount;
   private final Optional<MicrocksHealthEndpoint> health;
   private final CallerTeamSpace caller;

   public MicrocksConnectionResource(@ConfigProperty(name = "foundry.microcks.url") Optional<String> url,
         @ConfigProperty(name = "foundry.microcks.client-id", defaultValue = "foundry-reader") String serviceAccount,
         @ConfigProperty(name = "foundry.microcks.timeout", defaultValue = "2s") Duration timeout,
         CallerTeamSpace caller) {
      this.url = url;
      this.serviceAccount = serviceAccount;
      this.health = url.map(URI::create).map(microcks -> new MicrocksHealthEndpoint(microcks, timeout));
      this.caller = caller;
   }

   @GET
   public MicrocksConnection connection() {
      caller.teamSpaceId();
      return health.map(microcks -> new MicrocksConnection(true, url.orElseThrow(), serviceAccount, microcks.answers()))
            .orElseGet(() -> new MicrocksConnection(false, null, null, false));
   }

   /**
    * The Microcks of the instance as JSON: whether one is configured, its address,
    * the service account Foundry reads it with, whether it answers.
    */
   public record MicrocksConnection(boolean configured, String url, String serviceAccount, boolean reachable) {
   }
}
