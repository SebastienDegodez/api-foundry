package io.github.qa.foundry.app.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.app.ownership.UnlinkedImporterSources;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.infrastructure.microcks.ImporterRepositories;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.util.List;
import java.util.stream.StreamSupport;
import org.junit.jupiter.api.Test;

/**
 * What a real Microcks does to an importer whose import fails (API ownership
 * rule, fail closed), and how the Microcks connector reads it: Microcks keeps
 * the job's repository URL, records the error and drops its
 * {@code serviceRefs}, while the service stays; the connector keeps the
 * repository as unlinked for Claims API 0.9, whose {@code sourceArtifact} is
 * the artifact name of the job's URL, never as no repository. Only an importer
 * whose last import failed is unlinked, active or switched off since; one that
 * never ran, or whose file name no service carries, unlinks nothing; a failed
 * active importer keeps a switched-off one from deciding the owner. Needs
 * Docker (Testcontainers).
 */
class MicrocksFailedImportConnectorIT {
   private static final ApiIdentity CLAIMS = ApiIdentity.of("Claims API", "0.9");
   private static final RepositoryName CLAIMS_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/claims-api");

   private static final ApiIdentity DRAFT = ApiIdentity.of("Draft API", "1.0");
   private static final ApiIdentity PAUSED = ApiIdentity.of("Paused API", "1.0");
   private static final ApiIdentity HANDOVER = ApiIdentity.of("Handover API", "1.0");
   private static final ApiIdentity HANDOFF = ApiIdentity.of("Handoff API", "1.0");
   private static final RepositoryName GHOST = new RepositoryName(Forge.GITHUB, "payments/ghost-api");

   @Test
   void aFailedImportDropsTheServiceRefsAndTheConnectorKeepsTheRepositoryAsUnlinked() throws Exception {
      String url = UnlinkedImporterSources.microcks().getHttpEndpoint();
      JsonNode jobs = new ObjectMapper().readTree(HttpClient.newHttpClient()
            .send(HttpRequest.newBuilder(URI.create(url + "/api/jobs?page=0&size=200")).GET().build(),
                  HttpResponse.BodyHandlers.ofString())
            .body());
      JsonNode job = StreamSupport.stream(jobs.spliterator(), false)
            .filter(candidate -> candidate.path("repositoryUrl").asText().equals(UnlinkedImporterSources.IMPORTER))
            .findFirst().orElseThrow();

      assertTrue(job.path("serviceRefs").isMissingNode() || job.path("serviceRefs").isEmpty());
      assertEquals(UnlinkedImporterSources.IMPORTER + " cannot be downloaded", job.path("lastImportError").asText());
      assertTrue(job.path("mainArtifact").asBoolean());
      assertTrue(job.path("active").asBoolean());

      List<ImportedApi> imported = new MicrocksRestContracts(URI.create(url), Duration.ofSeconds(5),
            MicrocksServiceAccount.anonymous(),
            new ImporterRepositories(URI.create(UnlinkedImporterSources.GITHUB), URI.create("https://dev.azure.com")))
            .importedApis();
      ImportedApi claims = imported.stream().filter(api -> api.api().equals(CLAIMS)).findFirst().orElseThrow();

      assertEquals(List.of(), claims.repositories());
      assertEquals(List.of(CLAIMS_REPOSITORY), claims.unlinkedRepositories());
      assertFalse(imported.stream().filter(api -> !api.api().equals(CLAIMS))
            .anyMatch(api -> api.unlinkedRepositories().contains(CLAIMS_REPOSITORY)));
   }

   @Test
   void anImporterThatNeverRanUnlinksNothing() {
      String url = UnlinkedImporterSources.microcks().getHttpEndpoint();
      JsonNode job = MicrocksImporters.job(url, UnlinkedImporterSources.NEVER_RUN);

      assertTrue(job.path("serviceRefs").isMissingNode());
      assertTrue(job.path("lastImportError").isMissingNode());
      ImportedApi draft = api(imported(url), DRAFT);
      assertEquals(List.of(), draft.repositories());
      assertEquals(List.of(), draft.unlinkedRepositories());
   }

   @Test
   void aFailedImporterWhoseFileNoServiceCarriesUnlinksNoApi() {
      String url = UnlinkedImporterSources.microcks().getHttpEndpoint();

      assertFalse(
            MicrocksImporters.job(url, UnlinkedImporterSources.NO_SERVICE).path("lastImportError").asText().isBlank());
      assertFalse(imported(url).stream().anyMatch(api -> api.unlinkedRepositories().contains(GHOST)));
   }

   @Test
   void aFailedImporterSwitchedOffAfterwardsStillUnlinksItsApi() {
      String url = UnlinkedImporterSources.microcks().getHttpEndpoint();
      JsonNode job = MicrocksImporters.job(url, UnlinkedImporterSources.SWITCHED_OFF);

      assertFalse(job.path("active").asBoolean(true));
      assertFalse(job.path("lastImportError").asText().isBlank());
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, "payments/paused-api")),
            api(imported(url), PAUSED).unlinkedRepositories());
   }

   @Test
   void aFailedActiveImporterKeepsASwitchedOffImporterOfAnotherRepositoryFromDecidingTheOwnerButKeepsItsRepository() {
      ImportedApi handover = api(imported(UnlinkedImporterSources.microcks().getHttpEndpoint()), HANDOVER);

      assertEquals(List.of(), handover.repositories());
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, "payments/handover-api"),
            new RepositoryName(Forge.GITHUB, "shipping/handover-api")), handover.unlinkedRepositories());
   }

   @Test
   void aFailedActiveImporterOfAnUnboundRepositoryKeepsTheSwitchedOffImporterOfABoundOneAsUnlinked() {
      ImportedApi handoff = api(imported(UnlinkedImporterSources.microcks().getHttpEndpoint()), HANDOFF);

      assertEquals(List.of(), handoff.repositories());
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, "someone/handoff-api"),
            new RepositoryName(Forge.GITHUB, "shipping/handoff-api")), handoff.unlinkedRepositories());
   }

   private static List<ImportedApi> imported(String url) {
      return new MicrocksRestContracts(URI.create(url), Duration.ofSeconds(5), MicrocksServiceAccount.anonymous(),
            new ImporterRepositories(URI.create(UnlinkedImporterSources.GITHUB), URI.create("https://dev.azure.com")))
            .importedApis();
   }

   private static ImportedApi api(List<ImportedApi> imported, ApiIdentity api) {
      return imported.stream().filter(candidate -> candidate.api().equals(api)).findFirst().orElseThrow();
   }
}
