package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.OffsetDateTime;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.UUID;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * Story « Rendre les champs instables et masqués exploitables » through its
 * HTTP entry point and real Microcks in a container (E2.14, E2.15; FR-214,
 * FR-215): payments-team exports five reads of payment P-1 whose
 * {@code createdAt} and {@code requestId} change at every call and whose
 * payer's email, IBAN and holder arrive masked; the proposal of Payments API
 * 1.0 (a common API) writes the changing fields as Microcks expressions and
 * synthetic values in place of the masked email and IBAN, and notes the holder,
 * which no format or dictionary replaces, to complete. The examples file is
 * then imported into Microcks next to the contract: Microcks evaluates the
 * expressions, so two reads of P-1 answer two current dates and two different
 * UUIDs. Walking skeleton of S1_Claire obtient un createdAt et un requestId
 * dynamiques. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = UnstableFieldsSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-team")
class UnstableAndMaskedFieldsMicrocksIT {
   /**
    * The line of payments-team's iban-fr.csv its seed 4211 draws for payer.iban.
    */
   private static final String DICTIONARY_IBAN = "FR76 3000 6000 0107 1007 5678 907";

   @Inject
   OtlpReceiver receiver;

   // AC-01 — Champ instable rendu dynamique; AC-02 — Valeur stable conservée;
   // AC-03 — Valeur masquée remplacée au même format; AC-04 — Format inconnu
   // signalé
   @Test
   void AC01_AC02_AC03_AC04_microcksServesTheExpressionsAndTheSyntheticValuesFoundryWrites() throws Exception {
      List<ServerCall> reads = IntStream.range(0, 5).mapToObj(call -> new ServerCall("GET", "/payments/P-1", 200,
            "{\"id\":\"P-1\",\"status\":\"PAID\",\"createdAt\":\"2026-12-04T09:30:0" + call + "Z\","
                  + "\"requestId\":\"" + UUID.randomUUID() + "\","
                  + "\"payer\":{\"email\":\"***\",\"iban\":\"REDACTED\",\"holder\":\"***\",\"memo\":\"{{ request.body }}\"}}"))
            .toList();
      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, OtlpExports.export(reads, 0)).statusCode());

      JsonPath proposal = given().contentType("application/json")
            .body(Map.of("apiName", "Payments API", "apiVersion", "1.0")).post("/api/traffic/candidates").then()
            .statusCode(201).extract().jsonPath();
      assertEquals(List.of(5), proposal.getList("items.observedCalls"));
      assertEquals("microcks expression", origin(proposal, "response.body.createdAt"));
      assertEquals("microcks expression", origin(proposal, "response.body.requestId"));
      assertEquals("generators.format v1", origin(proposal, "response.body.payer.email"));
      // payments-team holds the dictionary iban-fr.csv, which ranks before the
      // generators (PRD §9)
      assertEquals("dictionary iban-fr.csv", origin(proposal, "response.body.payer.iban"));
      String examplesFile = proposal.getString("files[0].content");
      assertTrue(examplesFile.contains("{{ uuid() }}"), examplesFile);
      assertTrue(examplesFile.contains("{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}"), examplesFile);
      assertEquals(
            Set.of("response.body.payer.holder MaskedValueToComplete", "response.body.payer.memo ObservedTemplate"),
            Set.copyOf(proposal.<String>getList("items[0].notes.collect { it.path + ' ' + it.reason }")));
      assertFalse(examplesFile.contains("REDACTED"), examplesFile);

      SharedMicrocks microcks = imported(proposal.getString("files[0].path"), examplesFile);
      JsonPath first = served(microcks);
      JsonPath second = served(microcks);
      assertEquals("P-1", first.getString("id"));
      assertEquals("PAID", first.getString("status"));
      assertDoesNotThrow(() -> OffsetDateTime.parse(first.getString("createdAt")));
      assertDoesNotThrow(() -> UUID.fromString(first.getString("requestId")));
      assertNotEquals(first.getString("requestId"), second.getString("requestId"));
      assertTrue(first.getString("payer.email").endsWith("@example.com"), first.prettify());
      assertEquals(DICTIONARY_IBAN, first.getString("payer.iban"), first.prettify());
      assertEquals("***", first.getString("payer.holder"));
   }

   private static String origin(JsonPath proposal, String path) {
      return proposal.getString("items[0].values.find { it.path == '" + path + "' }.origin");
   }

   private static JsonPath served(SharedMicrocks microcks) {
      return given().urlEncodingEnabled(false)
            .baseUri(microcks.getRestMockEndpoint("Payments API", "1.0").replace(" ", "+")).accept(ContentType.JSON)
            .get("/payments/P-1").then().statusCode(200).extract().jsonPath();
   }

   private static SharedMicrocks imported(String path, String examplesFile) throws Exception {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      Path folder = Files.createTempDirectory("unstable-fields");
      Path examples = Files.writeString(folder.resolve(Path.of(path).getFileName()), examplesFile,
            StandardCharsets.UTF_8);
      microcks.importAsMainArtifact(ReferenceDatasets.path(UnstableFieldsSources.PAYMENTS_CONTRACT).toFile());
      microcks.importAsSecondaryArtifact(examples.toFile());
      return microcks;
   }
}
