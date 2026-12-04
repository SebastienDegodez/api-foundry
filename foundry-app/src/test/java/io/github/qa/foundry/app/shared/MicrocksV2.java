package io.github.qa.foundry.app.shared;

import static io.restassured.RestAssured.given;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import java.io.File;
import java.time.Duration;
import java.util.LinkedHashMap;
import java.util.Map;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.utility.DockerImageName;

/**
 * A Microcks v2 that imports Arazzo documents and verifies a workflow played
 * through its mocks. No official image exists yet: the image is named by the
 * system property {@value #IMAGE_PROPERTY} (for instance a local build,
 * {@code microcks-uber:v2-arazzo}), and the tests that need it are disabled
 * without it. The shared one is started once per test JVM, like
 * {@link SharedMicrocks}.
 *
 * <p>
 * Calls of its workflow API: {@code POST /api/workflows/documents/analysis} and
 * {@code POST /api/workflows/documents} (the document's YAML, its file name and
 * the link of each source description to an imported API), {@code POST
 * /api/workflows/sessions} (a document and a workflow), the mock calls carrying
 * {@value #SESSION_HEADER}, then {@code POST
 * /api/workflows/sessions/{id}/verification}.
 */
public final class MicrocksV2 {
   /** The system property naming the Microcks v2 image. */
   public static final String IMAGE_PROPERTY = "foundry.microcks-v2.image";
   /** Why the tests that need it are disabled without the property. */
   public static final String DISABLED_REASON = "Waiting for an official Microcks v2 image with Arazzo: run with -D"
         + IMAGE_PROPERTY + "=<image>";
   /** The header that ties a mock call to a workflow session. */
   public static final String SESSION_HEADER = "x-microcks-session";
   private static final String JVM_OPTIONS = "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC";

   private final String endpoint;
   private final MicrocksContainer own;

   private MicrocksV2(String endpoint, MicrocksContainer own) {
      this.endpoint = endpoint;
      this.own = own;
   }

   /** The Microcks v2 of this JVM, started on its first call. */
   public static MicrocksV2 shared() {
      return new MicrocksV2(SharedMicrocks.of("v2-arazzo", MicrocksV2::container).getHttpEndpoint(), null);
   }

   /**
    * A Microcks v2 of its own, for a test class that imports another version of an
    * API the shared one serves (an import replaces the API of the same name and
    * version). The class stops it with {@link #stop()} in its {@code @AfterAll}.
    */
   public static MicrocksV2 started() {
      MicrocksContainer own = container();
      own.start();
      return new MicrocksV2(own.getHttpEndpoint(), own);
   }

   /** Stops a Microcks v2 of its own; the shared one stays up. */
   public void stop() {
      if (own != null) {
         own.stop();
      }
   }

   private static MicrocksContainer container() {
      DockerImageName image = DockerImageName.parse(System.getProperty(IMAGE_PROPERTY))
            .asCompatibleSubstituteFor("quay.io/microcks/microcks-uber");
      return new MicrocksContainer(image).withEnv("JDK_JAVA_OPTIONS", JVM_OPTIONS)
            // Microcks v2 runs on Quarkus: no « Started MicrocksApplication » line.
            .waitingFor(Wait.forHttp("/api/health").forPort(8080).forStatusCode(200)
                  .withStartupTimeout(Duration.ofMinutes(2)));
   }

   public void importContract(File contract) throws Exception {
      MicrocksContainer.importArtifact(endpoint, contract, true);
   }

   /** Imports examples of an imported API, such as an APIExamples file. */
   public void importExamples(File examples) throws Exception {
      MicrocksContainer.importArtifact(endpoint, examples, false);
   }

   /**
    * Microcks' analysis of an Arazzo document whose source descriptions are linked
    * to the imported APIs named {@code name:version}.
    */
   public JsonPath analyse(String document, String fileName, Map<String, String> links) {
      return api().body(importRequest(document, fileName, links)).when().post("/api/workflows/documents/analysis")
            .then().log().ifValidationFails().statusCode(200).extract().jsonPath();
   }

   /** Imports an Arazzo document; answers the summary of the imported document. */
   public JsonPath importDocument(String document, String fileName, Map<String, String> links) {
      return api().body(importRequest(document, fileName, links)).when().post("/api/workflows/documents").then().log()
            .ifValidationFails().statusCode(201).extract().jsonPath();
   }

   /** Opens a session of a workflow; answers its id. */
   public String openSession(String documentId, String workflowId) {
      return api().body(Map.of("documentId", documentId, "workflowId", workflowId, "inputs", Map.of())).when()
            .post("/api/workflows/sessions").then().log().ifValidationFails().statusCode(201).extract().path("id");
   }

   /** A call to the mocks of an API, recorded in the session. */
   public RequestSpecification mock(String sessionId, String service, String version) {
      return given().baseUri(endpoint).basePath("/rest/" + service + "/" + version).header(SESSION_HEADER, sessionId)
            .contentType(ContentType.JSON).accept(ContentType.JSON);
   }

   /**
    * Microcks' verification of the calls a session recorded against its workflow.
    */
   public JsonPath verify(String sessionId) {
      return api().when().post("/api/workflows/sessions/{id}/verification", sessionId).then().log().ifValidationFails()
            .statusCode(200).extract().jsonPath();
   }

   private RequestSpecification api() {
      return given().baseUri(endpoint).contentType(ContentType.JSON).accept(ContentType.JSON);
   }

   private Map<String, Object> importRequest(String document, String fileName, Map<String, String> links) {
      JsonPath services = api().when().get("/api/services").then().statusCode(200).extract().jsonPath();
      Map<String, Object> refs = new LinkedHashMap<>();
      links.forEach((source, api) -> {
         String[] nameVersion = api.split(":", 2);
         Map<String, String> service = services
               .getMap("find { it.name == '" + nameVersion[0] + "' && it.version == '" + nameVersion[1] + "' }");
         if (service == null) {
            throw new IllegalStateException(api + " is not imported in Microcks: import its contract first");
         }
         refs.put(source, Map.of("serviceId", service.get("id"), "name", nameVersion[0], "version", nameVersion[1]));
      });
      return Map.of("content", document, "fileName", fileName, "links", refs);
   }
}
