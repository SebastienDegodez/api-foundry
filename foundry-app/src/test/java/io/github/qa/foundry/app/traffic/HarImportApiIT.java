package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertTrue;
import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.response.Response;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.Base64;
import java.util.zip.GZIPOutputStream;
import org.junit.jupiter.api.Test;

/**
 * Story « Importer un fichier HAR comme trafic » through its HTTP resource
 * (E2.17; FR-217), with real Microcks in a container holding API Pastry HAR
 * 2.0, served on {@code api-pastry.preprod.local}: the reference
 * {@code pastry-session.har} of 24 requests, 18 to that host and 6 to
 * {@code cdn.preprod.local}, gives 18 exchanges of payments-team, the others
 * ignored and counted, and the candidates of the API, one per class of calls
 * (E2.16); a HAR carrying an authorization header is refused naming it; what is
 * not a HAR, too large, too deep or a decompression bomb is refused, never with
 * a 500. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = HarImportSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-team")
class HarImportApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final String HAR = "/api/traffic/har";

   // AC-01 — Import d'un HAR; AC-02 — Hôtes hors périmètre ignorés
   @Test
   void AC01_AC02_theCallsToTheApiHostBecomeExchangesAndCandidatesAndTheOthersAreCounted() throws IOException {
      int before = exchanges();

      importing(bytes(HarImportSources.SESSION)).then().statusCode(200).body("exchanges", equalTo(18))
            .body("ignored", equalTo(6)).body("incomplete", equalTo(0));

      assertEquals(before + 18, exchanges());
      given().get("/api/traffic/exchanges").then().statusCode(200)
            .body("findAll { it.path == '/assets/app.js' }.size()", equalTo(0))
            .body("findAll { it.requestHeaders.containsKey(':authority') }.size()", equalTo(0))
            .body("find { it.path == '/pastry/Eclair%20Cafe' }.responseBody", containsString("Eclair Cafe"));
      int candidates = given().get("/api/traffic/candidates").then().statusCode(200)
            .body("apis.find { it.apiName == 'API Pastry HAR' }.changeable", equalTo(true)).extract()
            .path("apis.find { it.apiName == 'API Pastry HAR' }.candidates");
      // E2.16: the same 18 calls again fall in the classes already kept
      importing(bytes(HarImportSources.SESSION)).then().statusCode(200).body("exchanges", equalTo(18));
      assertEquals(before + 36, exchanges());
      given().get("/api/traffic/candidates").then().statusCode(200)
            .body("apis.find { it.apiName == 'API Pastry HAR' }.candidates", equalTo(candidates));
   }

   // AC-03 — Données sensibles refusées
   @Test
   void AC03_aHarCarryingAnAuthorizationHeaderIsRefusedNamingTheHeaderAndNothingIsKept() throws IOException {
      int before = exchanges();

      String message = importing(bytes(HarImportSources.SESSION_WITH_TOKEN)).then().statusCode(422)
            .body("reason", equalTo("HarCarriesCredentials")).body("message", containsString("authorization"))
            .body("message", not(containsString("eyJ"))).extract().path("message");

      assertFalse(message.contains("secret"), message);
      assertEquals(before, exchanges());
      given().header("Accept-Language", "fr").body(bytes(HarImportSources.SESSION_WITH_TOKEN)).post(HAR).then()
            .statusCode(422).body("message", containsString("authorization"));
   }

   // AC-03 — Données sensibles refusées, dans l'URL aussi
   @Test
   void AC03_aHarCarryingAnApiKeyInItsUrlIsRefusedNamingTheQueryParameterAndAMaskedOneIsDropped() {
      int before = exchanges();

      importing(pastryCall("Tartelette", "lang=fr&api_key=9f86d081884c7d65")).then().statusCode(422)
            .body("reason", equalTo("HarCarriesCredentials"))
            .body("message", containsString("the query parameter api_key"))
            .body("message", not(containsString("9f86d081884c7d65")));
      given().header("Accept-Language", "fr").contentType("application/octet-stream")
            .body(pastryCall("Tartelette", "lang=fr&api_key=9f86d081884c7d65")).post(HAR).then().statusCode(422)
            .body("message", containsString("le paramètre de requête api_key"));
      assertEquals(before, exchanges());

      importing(pastryCall("Tartelette", "lang=fr&api_key=REDACTED")).then().statusCode(200).body("exchanges",
            equalTo(1));
      given().get("/api/traffic/exchanges").then().statusCode(200)
            .body("find { it.path == '/pastry/Tartelette' }.query", equalTo("lang=fr"));
   }

   // AC-03 — the API key the contract in Microcks declares in the query
   @Test
   void AC03_theApiKeyTheContractDeclaresInTheQueryRefusesTheFileAndACommonNameDoesNot() {
      importing(pastryCall("Tartelette", "subscription-key=9f86d081884c7d65")).then().statusCode(422)
            .body("message", containsString("the query parameter subscription-key"))
            .body("message", not(containsString("9f86d081884c7d65")));

      importing(pastryCall("Chouquette", "code=FR&token=page-2&key=size")).then().statusCode(200).body("exchanges",
            equalTo(1));
      given().get("/api/traffic/exchanges").then().statusCode(200)
            .body("find { it.path == '/pastry/Chouquette' }.query", equalTo("code=FR&token=page-2&key=size"));
   }

   @Test
   void aRequestNamingItsHeadersTwiceIsRefusedWithoutReadingThem() {
      String headers = "\"headers\":["
            + String.join(",", java.util.Collections.nCopies(512, "{\"name\":\"x-h\",\"value\":\"v\"}")) + "]";
      String har = "{\"log\":{\"entries\":[{\"request\":{\"method\":\"GET\",\"url\":"
            + "\"http://api-pastry.preprod.local:8080/pastry/Huge\","
            + String.join(",", java.util.Collections.nCopies(100, headers)) + "},\"response\":{\"status\":200}}]}}";

      importing(har.getBytes(StandardCharsets.UTF_8)).then().statusCode(400).body("reason", equalTo("HarFieldRepeated"))
            .body("message", containsString("request.headers"));
      given().header("Accept-Language", "fr").contentType("application/octet-stream")
            .body(har.getBytes(StandardCharsets.UTF_8)).post(HAR).then().statusCode(400)
            .body("message", containsString("nomme deux fois le champ request.headers"));
   }

   @Test
   void whenMicrocksDoesNotAnswerTheImportIsRefusedWith503InsteadOfIgnoringEveryCall() throws IOException {
      int before = exchanges();
      MicrocksHolder.pause();
      try {
         importing(bytes(HarImportSources.SESSION)).then().statusCode(503).header("Retry-After", "30")
               .body("reason", equalTo("HarContractSourcesUnreachable")).body("message", containsString("microcks"));
         given().header("Accept-Language", "fr").contentType("application/octet-stream")
               .body(bytes(HarImportSources.SESSION)).post(HAR).then().statusCode(503)
               .body("message", containsString("n'ont pas pu être lus"));
      } finally {
         MicrocksHolder.resume();
      }
      assertEquals(before, exchanges());
   }

   @Test
   void aGzipHarIsReadAndADecompressionBombIsRefused() throws IOException {
      int before = exchanges();
      importing(gzip(bytes(HarImportSources.SESSION))).then().statusCode(200).body("exchanges", equalTo(18));

      byte[] bomb = gzip(
            ("{\"log\":{\"entries\":[" + " ".repeat(40 * 1024 * 1024) + "]}}").getBytes(StandardCharsets.UTF_8));
      importing(bomb).then().statusCode(413).body("reason", equalTo("HarTooLarge"));
      assertEquals(before + 18, exchanges());
   }

   @Test
   void whatIsNotAHarOrPastItsBoundsIsRefusedNeverWithA500() {
      importing(new byte[0]).then().statusCode(400).body("reason", equalTo("HarFileMissing"));
      importing("not json at all".getBytes(StandardCharsets.UTF_8)).then().statusCode(400).body("reason",
            equalTo("HarNotReadable"));
      importing("{\"log\":{\"version\":\"1.2\"}}".getBytes(StandardCharsets.UTF_8)).then().statusCode(400)
            .body("reason", equalTo("HarNotReadable"));
      importing(
            ("{\"log\":{\"entries\":[" + "[".repeat(200) + "]".repeat(200) + "]}}").getBytes(StandardCharsets.UTF_8))
            .then().statusCode(400).body("reason", equalTo("HarNotReadable"));
      importing(new byte[8 * 1024 * 1024 + 1]).then().statusCode(413).body("reason", equalTo("HarTooLarge"));
      importing(manyEntries(2_001)).then().statusCode(413).body("reason", equalTo("HarTooManyEntries")).body("message",
            containsString("2000"));
   }

   @Test
   void aBase64BodyPastTheBodyBoundIsLeftOutAndItsExchangeKeptIncomplete() {
      String huge = Base64.getEncoder().encodeToString(new byte[300 * 1024]);
      String har = "{\"log\":{\"entries\":[{\"request\":{\"method\":\"GET\",\"url\":"
            + "\"http://api-pastry.preprod.local:8080/pastry/Huge\",\"headers\":[]},\"response\":{\"status\":200,"
            + "\"headers\":[],\"content\":{\"mimeType\":\"application/json\",\"encoding\":\"base64\",\"text\":\"" + huge
            + "\"}}}]}}";

      importing(har.getBytes(StandardCharsets.UTF_8)).then().statusCode(200).body("exchanges", equalTo(1))
            .body("incomplete", equalTo(1));
   }

   private static byte[] pastryCall(String name, String query) {
      return ("{\"log\":{\"entries\":[{\"request\":{\"method\":\"GET\",\"url\":"
            + "\"http://api-pastry.preprod.local:8080/pastry/" + name + "?" + query + "\",\"headers\":[]},"
            + "\"response\":{\"status\":200,\"headers\":[],\"content\":{\"mimeType\":\"application/json\","
            + "\"text\":\"{}\"}}}]}}").getBytes(StandardCharsets.UTF_8);
   }

   private static Response importing(byte[] file) {
      return given().contentType("application/octet-stream").body(file).post(HAR);
   }

   private static int exchanges() {
      return given().get("/api/traffic/exchanges").then().statusCode(200).extract().jsonPath().getList("$").size();
   }

   private static byte[] bytes(String resource) throws IOException {
      return Files.readAllBytes(ReferenceDatasets.path(resource));
   }

   private static byte[] manyEntries(int count) {
      String entry = "{\"request\":{\"method\":\"GET\",\"url\":\"https://cdn.preprod.local/a.js\",\"headers\":[]},"
            + "\"response\":{\"status\":200,\"headers\":[],\"content\":{}}}";
      return ("{\"log\":{\"entries\":[" + String.join(",", java.util.Collections.nCopies(count, entry)) + "]}}")
            .getBytes(StandardCharsets.UTF_8);
   }

   private static byte[] gzip(byte[] content) throws IOException {
      ByteArrayOutputStream compressed = new ByteArrayOutputStream();
      try (GZIPOutputStream gzip = new GZIPOutputStream(compressed)) {
         gzip.write(content);
      }
      return compressed.toByteArray();
   }

   // E5.4: the CLI imports the same file through the same resource, and a file
   // Foundry refuses ends with 1 and its reason
   @Test
   void theCliImportsAHarAsTheSourcesScreenDoesAndEndsWithOneOnARefusal() {
      int before = exchanges();

      FoundryCliRun imported = FoundryCliRun.of(index, "traffic", "--har",
            ReferenceDatasets.path(HarImportSources.SESSION).toString());
      FoundryCliRun refused = FoundryCliRun.of(index, "traffic", "--har",
            ReferenceDatasets.path(HarImportSources.SESSION_WITH_TOKEN).toString(), "--lang", "fr");

      assertEquals(0, imported.exitCode(), imported.errors());
      assertEquals("HAR imported: 18 exchanges kept, 6 ignored (other hosts), 0 incomplete\n", imported.output());
      assertEquals(before + 18, exchanges());
      assertEquals(1, refused.exitCode(), refused.errors());
      assertTrue(refused.errors().contains("authorization") && !refused.errors().contains("eyJ"), refused.errors());
   }

}
