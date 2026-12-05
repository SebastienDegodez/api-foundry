package io.github.qa.foundry.app.shared;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.util.List;
import java.util.Map;
import java.util.stream.StreamSupport;

/**
 * Declares, in a real Microcks, the importer job of an API already imported
 * (API ownership rule): {@code POST /api/jobs} with its repository URL and the
 * service it imported, as Microcks records an importer once it ran. Microcks
 * never fetches the URL: creating a job does not run it, and the shared
 * containers switch its scheduled refresh off ({@code SharedMicrocks}), so the
 * tests need no network, and Foundry reads the job exactly as Microcks serves
 * it ({@code GET /api/jobs}).
 */
public final class MicrocksImporters {
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final HttpClient CLIENT = HttpClient.newHttpClient();

   private MicrocksImporters() {
   }

   /**
    * The main artifact of this API is imported from this repository URL, by an
    * active importer (created as is: Microcks does not fetch the URL then).
    */
   public static void declare(String microcks, String repositoryUrl, String service, String version) {
      declare(microcks, repositoryUrl, service, version, Importer.ACTIVE_MAIN);
   }

   /** An importer of this API, active or not, of its main artifact or not. */
   public static void declare(String microcks, String repositoryUrl, String service, String version,
         Importer importer) {
      try {
         JsonNode services = JSON.readTree(
               CLIENT.send(HttpRequest.newBuilder(URI.create(microcks + "/api/services?page=0&size=200")).GET().build(),
                     HttpResponse.BodyHandlers.ofString()).body());
         String id = StreamSupport.stream(services.spliterator(), false)
               .filter(node -> node.path("name").asText().equals(service)
                     && node.path("version").asText().equals(version))
               .findFirst().orElseThrow(() -> new IllegalStateException(service + " " + version + " in Microcks"))
               .path("id").asText();
         String job = JSON.writeValueAsString(Map.of("name", service + " " + version + " importer", "repositoryUrl",
               repositoryUrl, "mainArtifact", importer.mainArtifact(), "active", importer.active(), "serviceRefs",
               List.of(Map.of("serviceId", id, "name", service, "version", version))));
         HttpResponse<String> created = CLIENT.send(HttpRequest.newBuilder(URI.create(microcks + "/api/jobs"))
               .header("Content-Type", "application/json").POST(HttpRequest.BodyPublishers.ofString(job)).build(),
               HttpResponse.BodyHandlers.ofString());
         if (created.statusCode() != 201) {
            throw new IllegalStateException("Microcks refused the importer: " + created.statusCode());
         }
      } catch (IOException failed) {
         throw new IllegalStateException("declare an importer in Microcks", failed);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(interrupted);
      }
   }

   /**
    * How an importer imports: active or not, the main artifact or a secondary one.
    */
   public enum Importer {
      ACTIVE_MAIN(true, true), INACTIVE_MAIN(false, true), ACTIVE_SECONDARY(true, false);

      private final boolean active;
      private final boolean mainArtifact;

      Importer(boolean active, boolean mainArtifact) {
         this.active = active;
         this.mainArtifact = mainArtifact;
      }

      boolean active() {
         return active;
      }

      boolean mainArtifact() {
         return mainArtifact;
      }
   }
}
