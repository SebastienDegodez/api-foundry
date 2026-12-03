package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractNotReadable.Reason;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.RuleChoices;
import io.github.qa.foundry.domain.contract.RuleFamily;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.PropertyName;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The outline of the audit's reference contract
 * {@code reference/order-api-1.3-audit/order-api.yaml} (E1.9): the operations,
 * responses, references and names the Gherkin bindings of the audit give the
 * rules, at the same lines; never a name or a reference inside an example.
 */
class YamlContractOutlinesTest {
   private static final String ORDER_API = "reference/order-api-1.3-audit/order-api.yaml";
   private static final String CLAIMS_API = "reference/claims-api-0.9-security/claims-api.yaml";
   private static final String HEAD = "openapi: 3.0.3\ninfo: {title: Bomb API, version: '1'}\n";

   private final YamlContractOutlines outlines = new YamlContractOutlines();

   @Test
   void readsTheApiItsOperationsAndTheirResponsesAtTheirLines() {
      ContractOutline outline = outlines.outline(read(ORDER_API));

      assertEquals(ApiIdentity.of("Order API", "1.3"), outline.api());
      assertEquals(
            List.of("POST /orders 8 [201 WITH_EXAMPLE]", "GET /orders/{orderId} 35 [200 WITHOUT_EXAMPLE, 404 NONE]",
                  "GET /shipments 53 [200 WITH_EXAMPLE, 400 NONE]"),
            outline.operations().values().stream().map(YamlContractOutlinesTest::operation).toList());
   }

   @Test
   void readsEveryReferenceAtItsLineAndTheDeclaredPointers() {
      ContractOutline outline = outlines.outline(read(ORDER_API));

      assertEquals(List.of("#/components/schemas/Adress POST /orders 20", "#/components/schemas/Order POST /orders 27",
            "#/components/schemas/Order GET /orders/{orderId} 49", "#/components/schemas/Shipment GET /shipments 69"),
            outline.references().written().stream().map(YamlContractOutlinesTest::reference).toList());
      assertEquals(List.of("#/components/schemas/Adress"),
            outline.references().unresolved().stream().map(Reference::target).toList());
      assertTrue(outline.references().declared().contains("#/components/schemas/Address"));
   }

   @Test
   void readsTheNamesOfParametersAndPropertiesButNeverOfAnExample() {
      ContractOutline outline = outlines.outline(read(ORDER_API));

      assertEquals(
            List.of("customerId POST /orders 17", "shippingAddress POST /orders 19", "orderId GET /orders/{orderId} 38",
                  "order_id GET /shipments 56", "street #/components/schemas/Address 82",
                  "city #/components/schemas/Address 84", "orderId #/components/schemas/Order 89",
                  "customerId #/components/schemas/Order 91", "status #/components/schemas/Order 93",
                  "carrier #/components/schemas/Shipment 98", "trackingCode #/components/schemas/Shipment 100"),
            outline.names().values().stream().map(YamlContractOutlinesTest::name).toList());
   }

   @Test
   void readsAJsonContractIndentedWithTabs() {
      String json = "{\n\t\"openapi\": \"3.0.3\",\n\t\"info\": {\"title\": \"Tabbed API\", \"version\": \"1.0\"},\n"
            + "\t\"paths\": {\"/items\": {\"get\": {\"parameters\": [{\"name\": \"X-Trace\", \"in\": \"header\"}],"
            + " \"responses\": {\"4XX\": {\"description\": \"no\"}}}}}\n}\n";

      ContractOutline outline = outlines.outline(json);

      assertEquals(List.of("GET /items 4 [4XX NONE]"),
            outline.operations().values().stream().map(YamlContractOutlinesTest::operation).toList());
      assertEquals(List.of(), outline.names().values());
   }

   @ParameterizedTest
   @ValueSource(strings = {"swagger: '2.0'\ninfo: {title: Old API, version: '1'}\n", "openapi: 3.0.3\npaths: {}\n",
         "openapi: 3.0.3\ninfo: {title: Untitled}\n", "[a, b]\n", "openapi: [3\n", ""})
   void refusesWhatIsNotAnOpenApi3Document(String content) {
      assertThrows(ContractNotReadable.class, () -> outlines.outline(content));
   }

   @Test
   void refusesARecursiveAnchorInsteadOfWalkingItForever() {
      String recursive = HEAD + "components:\n  schemas:\n    A: &a\n      properties:\n        b: *a\n";

      assertThrows(ContractNotReadable.class, () -> outlines.outline(recursive));
   }

   @Test
   void refusesAnAliasBombOfFiftyAliases() {
      assertThrows(ContractNotReadable.class, () -> outlines.outline(bomb(25, "{x: 1}")));
   }

   @Test
   void refusesAliasesThatExpandBeyondTheDocumentsText() {
      StringBuilder wide = new StringBuilder("{");
      for (int key = 0; key < 1000; key++) {
         wide.append("k").append(key).append(": ").append(key).append(", ");
      }
      assertThrows(ContractNotReadable.class, () -> outlines.outline(bomb(5, wide.append("z: 0}").toString())));
   }

   @Test
   void readsAContractThatSharesAResponseThroughAnAnchor() {
      String shared = HEAD + "paths:\n  /orders:\n    get:\n      responses:\n        '400': &problem\n"
            + "          description: Bad\n    post:\n      responses:\n        '400': *problem\n";

      assertEquals(List.of("GET /orders 5 [400 NONE]", "POST /orders 9 [400 NONE]"),
            outlines.outline(shared).operations().values().stream().map(YamlContractOutlinesTest::operation).toList());
   }

   @Test
   void refusesAnOperationWrittenTwiceInOnePath() {
      String twice = HEAD + "paths:\n  /orders:\n    post:\n      responses: {'201': {description: A}}\n"
            + "    post:\n      responses: {'400': {description: B}}\n";

      assertThrows(ContractNotReadable.class, () -> outlines.outline(twice));
   }

   @Test
   // GET /health declares itself public (security: []), the loopback server and
   // the strings bounded by a pattern or only answered are no findings
   void readsWhatTheSecurityRulesNeedAndGivesOneFindingPerOwaspCategory() {
      ContractOutline outline = outlines.outline(read(CLAIMS_API));
      Ruleset security = Ruleset.of(new RuleIdentity("claims-team", 1), RuleChoices.of(List.of("security"), Map.of()));

      assertEquals(
            List.of("API1:2023 GET /claims/{claimId} 20", "API1:2023 DELETE /claims/{claimId} 29",
                  "API2:2023 GET /claims/{claimId} 20", "API3:2023 POST /claims 43", "API4:2023 POST /claims 53",
                  "API5:2023 DELETE /claims/{claimId} 29", "API6:2023 DELETE /claims/{claimId} 29",
                  "API6:2023 POST /claims 36", "API7:2023 callbackUrl POST /claims 46", "API8:2023 #/servers/0 7",
                  "API9:2023 #/servers/0 7",
                  "API10:2023 HTTP://schemas.example.com/policy.yaml #/components/schemas/Claim 89"),
            security.audit(outline).findings().values().stream()
                  .filter(finding -> finding.citation().rule().family() == RuleFamily.SECURITY)
                  .map(YamlContractOutlinesTest::finding).toList());
   }

   @Test
   void aKeyRepeatedInAnExamplePayloadIsNotAContractDefect() {
      ContractOutline outline = outlines.outline(read(CLAIMS_API));

      assertEquals(ApiIdentity.of("Claims API", "0.9"), outline.api());
   }

   @Test
   void aPropertyOrAPathNamedExamplesIsStillCheckedForKeysWrittenTwice() {
      String property = HEAD + "components:\n  schemas:\n    Box:\n      properties:\n        examples:\n"
            + "          type: string\n          type: integer\n";
      String path = HEAD + "paths:\n  /examples:\n    get: {}\n    get: {}\n";
      String parameterExample = HEAD + "paths:\n  /boxes:\n    get:\n      parameters:\n        - name: q\n"
            + "          in: query\n          examples:\n            two:\n              value: {a: 1, a: 2}\n"
            + "      responses: {'200': {description: A}}\n";

      assertEquals(List.of(Reason.DUPLICATE_KEY, Reason.DUPLICATE_KEY), List.of(reason(property), reason(path)));
      assertEquals(List.of("GET /boxes"), outlines.outline(parameterExample).operations().values().stream()
            .map(operation -> operation.location().site().name()).toList());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"swagger: '2.0'|NOT_OPENAPI", "'[a, b]'|NOT_OPENAPI"})
   void namesWhyADocumentIsNotReadable(String content, Reason reason) {
      assertEquals(reason, assertThrows(ContractNotReadable.class, () -> outlines.outline(content)).reason());
   }

   @Test
   void namesAliasesDuplicateKeysAndSizeAsTheirOwnReasons() {
      String twice = HEAD + "paths:\n  /orders:\n    post: {}\n    post: {}\n";
      String recursive = HEAD + "components:\n  schemas:\n    A: &a\n      properties:\n        b: *a\n";

      assertEquals(List.of(Reason.ALIASES, Reason.ALIASES, Reason.DUPLICATE_KEY, Reason.TOO_LARGE),
            List.of(reason(bomb(25, "{x: 1}")), reason(recursive), reason(twice),
                  reason(HEAD + "x: '" + "a".repeat(8 * 1024 * 1024) + "'\n")));
   }

   private Reason reason(String content) {
      return assertThrows(ContractNotReadable.class, () -> outlines.outline(content)).reason();
   }

   private static String finding(Finding finding) {
      return String.join(" ", finding.observation().arguments().values()) + " " + String.join(", ",
            finding.observation().locations().values().stream().map(YamlContractOutlinesTest::location).toList());
   }

   /**
    * {@code levels} mappings, each holding the previous one twice: 2^levels copies
    * of the leaf for 2 x levels aliases.
    */
   private static String bomb(int levels, String leaf) {
      StringBuilder yaml = new StringBuilder(HEAD).append("components:\n  schemas:\n    l0: &a0 ").append(leaf)
            .append('\n');
      for (int level = 1; level <= levels; level++) {
         yaml.append("    l").append(level).append(": &a").append(level).append(" {x: *a").append(level - 1)
               .append(", y: *a").append(level - 1).append("}\n");
      }
      return yaml.toString();
   }

   private static String operation(OperationOutline operation) {
      return location(operation.location()) + " " + operation.responses().values().stream()
            .map(response -> response.status() + " " + response.body()).toList();
   }

   private static String reference(Reference reference) {
      return reference.target() + " " + location(reference.location());
   }

   private static String name(PropertyName name) {
      return name.spelling() + " " + location(name.location());
   }

   private static String location(Location location) {
      return location.site().name() + " " + location.line().number();
   }

   static String read(String resource) {
      try {
         return Files.readString(Path.of("src/test/resources", resource));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
