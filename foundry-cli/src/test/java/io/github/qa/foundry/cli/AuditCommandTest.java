package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * {@code foundry audit} in a pipeline (E1.9, E1.19, E1.6; example 3 of the
 * story « Auditer son contrat »): the four findings of Order API 1.3 printed
 * and written as {@code order-api.sarif}, exit code 2 for its errors; a
 * contract without defect gives a SARIF report without result and exit code 0.
 */
class AuditCommandTest {
   private static final String ORDER_API = "src/test/resources/reference/order-api-1.3-audit/order-api.yaml";
   private static final String PAYMENT_API = "src/test/resources/reference/payment-api-2.1-audit/payment-api.yaml";

   @TempDir
   Path directory;

   @Test
   void theAuditOfOrderApiPrintsItsFourFindingsWritesTheirSarifReportAndExitsTwo() throws IOException {
      Path sarif = directory.resolve("order-api.sarif");

      CliRun run = CliRun.in(Map.of("LANG", "en_US.UTF-8"), "audit", "--contract", ORDER_API, "--sarif",
            sarif.toString());

      assertEquals(2, run.exitCode(), run.errors());
      assertEquals(String.join(System.lineSeparator(), "Order API 1.3, ruleset foundry v1",
            "error audit.references v1 POST /orders:20: Unresolved reference #/components/schemas/Adress",
            "error audit.error-responses v1 POST /orders:8: No 4xx response declared",
            "warning audit.examples v1 GET /orders/{orderId}:35: Missing examples",
            "warning audit.naming v1 GET /orders/{orderId}:38, GET /shipments:56: Inconsistent naming orderId / order_id",
            "4 findings: 2 errors, 2 warnings", "Written: " + sarif, ""), run.output());
      JsonNode results = new ObjectMapper().readTree(Files.readString(sarif)).path("runs").path(0).path("results");
      assertEquals(4, results.size());
      assertEquals(ORDER_API, results.path(0).path("locations").path(0).path("physicalLocation")
            .path("artifactLocation").path("uri").asText());
   }

   @Test
   void aContractWithoutDefectGivesAnEmptyReportAndExitsZeroInFrench() throws IOException {
      Path sarif = directory.resolve("payment-api.sarif");

      CliRun run = CliRun.in(Map.of("LANG", "fr_FR.UTF-8"), "audit", "--contract", PAYMENT_API, "--sarif",
            sarif.toString());

      assertEquals(0, run.exitCode(), run.errors());
      assertTrue(run.output().contains("0 constats : 0 erreurs, 0 avertissements"), run.output());
      assertEquals(0, new ObjectMapper().readTree(Files.readString(sarif)).path("runs").path(0).path("results").size());
   }

   @Test
   void aFileThatIsNotAnOpenApi3ContractExitsOne() throws IOException {
      Path swagger = Files.writeString(directory.resolve("swagger.yaml"), "swagger: '2.0'\n");

      CliRun run = CliRun.in(Map.of("LANG", "en_US.UTF-8"), "audit", "--contract", swagger.toString());

      assertEquals(1, run.exitCode());
      assertEquals("the contract is not an OpenAPI 3.x document in YAML or JSON" + System.lineSeparator(),
            run.errors());
   }

   @Test
   void aContractRefusedBeforeBeingReadSaysWhyInsteadOfNotOpenApi() throws IOException {
      Path twice = Files.writeString(directory.resolve("twice.yaml"),
            "openapi: 3.0.3\ninfo: {title: Twice, version: '1'}\npaths:\n  /a:\n    get: {}\n    get: {}\n");

      CliRun run = CliRun.in(Map.of("LANG", "fr_FR.UTF-8"), "audit", "--contract", twice.toString());

      assertEquals(1, run.exitCode());
      assertEquals("le contrat est refusé avant d'être lu : il écrit deux fois la même clé dans un même objet"
            + " (hors exemple)" + System.lineSeparator(), run.errors());
   }
}
