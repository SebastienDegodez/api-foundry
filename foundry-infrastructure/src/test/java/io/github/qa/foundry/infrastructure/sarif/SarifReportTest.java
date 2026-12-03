package io.github.qa.foundry.infrastructure.sarif;

import static org.junit.jupiter.api.Assertions.assertEquals;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.networknt.schema.InputFormat;
import com.networknt.schema.Schema;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.RuleChoices;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.infrastructure.openapi.YamlContractOutlines;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.stream.StreamSupport;
import org.junit.jupiter.api.Test;

/**
 * The SARIF report of the audit's reference contracts (E1.19), validated
 * against the SARIF 2.1.0 schema of OASIS: Order API 1.3 gives its four
 * findings with their artifact and lines, Payment API 2.1 a run without result.
 */
class SarifReportTest {
   private static final Schema SARIF = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_4)
         .getSchema(read("schema/sarif-schema-2.1.0.json"), InputFormat.JSON);
   private static final RuleWording WORDING = new RuleWording() {
      @Override
      public String title(RuleIdentity rule) {
         return "title " + rule.id();
      }

      @Override
      public String message(RuleIdentity rule, List<String> arguments) {
         return rule.id() + " " + String.join(" ", arguments);
      }

      @Override
      public String explanation(RuleIdentity rule) {
         return "why " + rule.id();
      }
   };

   private final SarifReport report = new SarifReport(WORDING);

   @Test
   void aReportOfFourFindingsKeepsTheArtifactAndTheLinesOfEach() throws IOException {
      String sarif = report.write(audit("reference/order-api-1.3-audit/order-api.yaml", "contracts/order-api.yaml"));

      assertEquals(List.of(), SARIF.validate(sarif, InputFormat.JSON));
      JsonNode run = new ObjectMapper().readTree(sarif).path("runs").path(0);
      assertEquals(List.of("audit.references error contracts/order-api.yaml:20 POST /orders",
            "audit.error-responses error contracts/order-api.yaml:8 POST /orders",
            "audit.examples warning contracts/order-api.yaml:35 GET /orders/{orderId}",
            "audit.naming warning contracts/order-api.yaml:38 GET /orders/{orderId}, contracts/order-api.yaml:56 GET /shipments"),
            elements(run.path("results")).stream().map(SarifReportTest::result).toList());
      assertEquals("audit.references #/components/schemas/Adress. why audit.references (audit.references v1)",
            run.path("results").path(0).path("message").path("text").asText());
      assertEquals(
            List.of("audit.references v1 validity", "audit.error-responses v1 error-responses",
                  "audit.examples v1 examples", "audit.naming v1 naming"),
            elements(run.path("tool").path("driver").path("rules")).stream()
                  .map(rule -> rule.path("name").asText() + " " + rule.path("properties").path("family").asText())
                  .toList());
      assertEquals(3, run.path("results").path(3).path("ruleIndex").asInt());
   }

   @Test
   void aContractWithoutDefectGivesARunWithoutResult() throws IOException {
      String sarif = report.write(audit("reference/payment-api-2.1-audit/payment-api.yaml", "Payment API-2.1.yaml"));

      assertEquals(List.of(), SARIF.validate(sarif, InputFormat.JSON));
      JsonNode run = new ObjectMapper().readTree(sarif).path("runs").path(0);
      assertEquals(0, run.path("results").size());
      assertEquals("foundry v1", run.path("tool").path("driver").path("properties").path("ruleset").asText());
   }

   @Test
   void aFileOutsideTheWorkingDirectoryKeepsItsFileUriAndAPathWithASpaceIsEncoded() throws IOException {
      String outside = report
            .write(audit("reference/order-api-1.3-audit/order-api.yaml", "file:///C:/work/order%20api.yaml"));
      String spaced = report.write(audit("reference/order-api-1.3-audit/order-api.yaml", "Order API-1.3.yaml"));

      assertEquals(List.of(), SARIF.validate(outside, InputFormat.JSON));
      assertEquals(List.of("file:///C:/work/order%20api.yaml", "Order%20API-1.3.yaml"),
            List.of(uri(outside), uri(spaced)));
   }

   @Test
   void aTeamRulesetNamesItsDisabledRulesAndEachSecurityResultItsOwaspCategory() throws IOException {
      ContractOutline outline = new YamlContractOutlines()
            .outline(read("reference/claims-api-0.9-security/claims-api.yaml"));
      String sarif = report
            .write(
                  new ContractAudit(
                        new AuditedContract(outline.api(), new ContractOrigin(SourceKind.GIT, "claims-api.yaml")),
                        Ruleset
                              .of(new RuleIdentity("claims-team", 2),
                                    RuleChoices.of(List.of("security"), Map.of("audit.naming", "disabled")))
                              .audit(outline)));

      assertEquals(List.of(), SARIF.validate(sarif, InputFormat.JSON));
      JsonNode run = new ObjectMapper().readTree(sarif).path("runs").path(0);
      JsonNode ruleset = run.path("tool").path("driver").path("properties");
      assertEquals(List.of("claims-team v2", "audit.naming v1"),
            List.of(ruleset.path("ruleset").asText(), ruleset.path("disabledRules").path(0).asText()));
      List<String> categories = elements(run.path("results")).stream()
            .filter(result -> result.path("ruleId").asText().startsWith("security."))
            .map(result -> result.path("properties").path("owaspCategory").asText()).distinct().toList();
      assertEquals(List.of("API1:2023", "API2:2023", "API3:2023", "API4:2023", "API5:2023", "API6:2023", "API7:2023",
            "API8:2023", "API9:2023", "API10:2023"), categories);
      assertEquals(false,
            elements(run.path("results")).stream()
                  .filter(result -> !result.path("ruleId").asText().startsWith("security."))
                  .anyMatch(result -> result.has("properties")));
   }

   @Test
   void theSchemaRefusesALogThatIsNotSarif() {
      assertEquals(false, SARIF.validate("{\"version\": \"2.0.0\", \"runs\": [{}]}", InputFormat.JSON).isEmpty());
   }

   @Test
   void theSameAuditGivesTheSameBytes() {
      ContractAudit audit = audit("reference/order-api-1.3-audit/order-api.yaml", "Order API-1.3.yaml");

      assertEquals(report.write(audit), report.write(audit));
   }

   private static ContractAudit audit(String resource, String artifact) {
      ContractOutline outline = new YamlContractOutlines().outline(read(resource));
      return new ContractAudit(new AuditedContract(outline.api(), new ContractOrigin(SourceKind.GIT, artifact)),
            Ruleset.foundry().audit(outline));
   }

   private static String result(JsonNode result) {
      return result.path("ruleId").asText() + " " + result.path("level").asText() + " "
            + String.join(", ", elements(result.path("locations")).stream().map(SarifReportTest::location).toList());
   }

   private static String location(JsonNode location) {
      JsonNode physical = location.path("physicalLocation");
      return physical.path("artifactLocation").path("uri").asText() + ":"
            + physical.path("region").path("startLine").asInt() + " "
            + location.path("logicalLocations").path(0).path("fullyQualifiedName").asText();
   }

   private static String uri(String sarif) throws IOException {
      return new ObjectMapper().readTree(sarif).path("runs").path(0).path("results").path(0).path("locations").path(0)
            .path("physicalLocation").path("artifactLocation").path("uri").asText();
   }

   private static List<JsonNode> elements(JsonNode array) {
      return StreamSupport.stream(array.spliterator(), false).toList();
   }

   private static String read(String resource) {
      try {
         return Files.readString(Path.of("src/test/resources", resource));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
