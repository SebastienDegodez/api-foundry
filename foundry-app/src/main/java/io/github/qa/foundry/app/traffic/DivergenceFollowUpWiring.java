package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.api.RetrieveContractDeparturesHandler;
import io.github.qa.foundry.application.design.command.DecideDivergenceHandler;
import io.github.qa.foundry.application.design.port.DivergenceDecisionClock;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.ListDivergenceFollowUpsHandler;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.application.design.query.ProposeMicrocksTestHandler;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestServices;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import io.github.qa.foundry.infrastructure.persistence.design.FileDivergenceDecisionJournal;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.net.URI;
import java.nio.file.Path;
import java.time.Clock;
import java.time.Duration;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the follow-up of the divergences (E2.6, E2.10, E2.13):
 * Test design's follow-ups and decisions wired to the field divergences, the
 * divergence settings of each team's {@code .foundry/config.yaml}, the
 * divergence decisions journal, one file per team space under
 * {@code foundry.decisions.directory}, beside the path decisions, and the
 * services Microcks holds, read with Foundry's read-only service account.
 */
@Singleton
public class DivergenceFollowUpWiring {
   @Produces
   @Singleton
   DivergenceDecisionJournal divergenceDecisionJournal(
         @ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileDivergenceDecisionJournal(directory);
   }

   @Produces
   @Singleton
   DivergenceDecisionClock divergenceDecisionClock() {
      return Clock.systemUTC()::instant;
   }

   @Produces
   @Singleton
   TeamDivergenceSettings teamDivergenceSettings(
         @ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamFolder(directory);
   }

   /**
    * The services Microcks holds (E2.10); without {@code foundry.microcks.url},
    * none: no test can be proposed.
    */
   @Produces
   @Singleton
   MicrocksServices microcksServices(@ConfigProperty(name = "foundry.microcks.url") Optional<String> url,
         @ConfigProperty(name = "foundry.microcks.timeout", defaultValue = "2s") Duration timeout,
         @ConfigProperty(name = "foundry.microcks.client-id", defaultValue = "foundry-reader") String clientId,
         @ConfigProperty(name = "foundry.microcks.client-secret-path") Optional<Path> clientSecret,
         @ConfigProperty(name = "foundry.microcks.token-url") Optional<URI> tokenUrl) {
      MicrocksServiceAccount reader = MicrocksServiceAccount.withSecretFile(tokenUrl, clientId, clientSecret);
      return url.<MicrocksServices>map(microcks -> new MicrocksRestServices(URI.create(microcks), timeout, reader))
            .orElseGet(() -> api -> Optional.empty());
   }

   @Produces
   @Singleton
   ListDivergenceFollowUpsHandler listDivergenceFollowUps(ListFieldDivergencesHandler divergences,
         TeamDivergenceSettings settings, DivergenceDecisionJournal journal) {
      return new ListDivergenceFollowUpsHandler(divergences, settings, journal);
   }

   @Produces
   @Singleton
   DecideDivergenceHandler decideDivergence(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal, DivergenceDecisionClock clock) {
      return new DecideDivergenceHandler(divergences, settings, journal, clock);
   }

   @Produces
   @Singleton
   ProposeMicrocksTestHandler proposeMicrocksTest(ListFieldDivergencesHandler divergences, MicrocksServices services) {
      return new ProposeMicrocksTestHandler(divergences, services);
   }

   @Produces
   @Singleton
   RetrieveContractDeparturesHandler retrieveContractDepartures(ListFieldDivergencesHandler divergences,
         TeamDivergenceSettings settings, DivergenceDecisionJournal journal) {
      return new RetrieveContractDeparturesHandler(divergences, settings, journal);
   }
}
