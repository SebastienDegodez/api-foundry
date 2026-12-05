package io.github.qa.foundry.app.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.app.ownership.UnlinkedImporterSources;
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
 * the artifact name of the job's URL, never as no repository. Needs Docker
 * (Testcontainers).
 */
class MicrocksFailedImportConnectorIT {
   private static final ApiIdentity CLAIMS = ApiIdentity.of("Claims API", "0.9");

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
      assertTrue(job.path("mainArtifact").asBoolean() && job.path("active").asBoolean());

      List<ImportedApi> imported = new MicrocksRestContracts(URI.create(url), Duration.ofSeconds(5),
            MicrocksServiceAccount.anonymous(),
            new ImporterRepositories(URI.create(UnlinkedImporterSources.GITHUB), URI.create("https://dev.azure.com")))
            .importedApis();
      ImportedApi claims = imported.stream().filter(api -> api.api().equals(CLAIMS)).findFirst().orElseThrow();

      assertEquals(List.of(), claims.repositories());
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, "payments/claims-api")), claims.unlinkedRepositories());
      assertFalse(imported.stream().filter(api -> !api.api().equals(CLAIMS))
            .anyMatch(api -> !api.unlinkedRepositories().isEmpty()));
   }
}
