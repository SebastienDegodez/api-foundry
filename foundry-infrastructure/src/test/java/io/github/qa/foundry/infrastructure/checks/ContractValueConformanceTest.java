package io.github.qa.foundry.infrastructure.checks;

import static org.junit.jupiter.api.Assertions.assertEquals;

import com.sun.net.httpserver.HttpServer;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.io.IOException;
import java.net.InetSocketAddress;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicInteger;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * An edited value against the schema of the contract at its path (E5.5): the
 * request body member by member, the response of the example's status, a path
 * parameter, an item of a list; each constraint named with what the schema
 * allows. The rows of AC-01 to AC-03 of « Éditer un exemple avec validation du
 * schéma en direct » come first.
 */
class ContractValueConformanceTest {
   private static final String CONTRACT = """
         openapi: 3.0.3
         info: {title: API Pastry, version: "2.0"}
         paths:
           /pastry/{name}:
             parameters:
               - {name: name, in: path, required: true, schema: {type: string, minLength: 2}}
             patch:
               requestBody:
                 required: true
                 content:
                   application/json:
                     schema: {$ref: "#/components/schemas/Order"}
               responses:
                 "200":
                   description: changed
                   content:
                     application/json:
                       schema: {$ref: "#/components/schemas/Order"}
                 "4XX":
                   description: refused
                   content:
                     application/json:
                       schema:
                         type: object
                         properties:
                           code: {type: integer}
                 default:
                   description: failed
                   content:
                     application/json:
                       schema:
                         type: object
                         properties:
                           reason: {type: string, enum: [timeout]}
         components:
           schemas:
             Order:
               type: object
               required: [name, price, customer]
               properties:
                 name: {type: string}
                 price: {type: number, minimum: 0.01, maximum: 999.99, example: 4.4}
                 description: {type: string}
                 size: {type: string, enum: [S, M, L]}
                 code: {type: string, pattern: "^[A-Z]{3}$"}
                 note: {type: string, nullable: true}
                 tags:
                   type: array
                   items: {type: string, maxLength: 5}
                 customer:
                   type: object
                   required: [email]
                   properties:
                     email: {type: string, format: email}
                     phone: {type: string}
                 label: {type: string, enum: [example, title, description]}
                 pet:
                   oneOf:
                     - type: object
                       properties:
                         name: {type: string, maxLength: 3}
                 box:
                   anyOf:
                     - type: object
                       required: [width]
                       properties:
                         width: {type: integer, minimum: 1}
         """;
   private static final String CONTRACT_31 = """
         openapi: 3.1.0
         info: {title: API Pastry, version: "2.0"}
         paths:
           /pastry/{name}:
             patch:
               requestBody:
                 required: true
                 content:
                   application/json:
                     schema: {$ref: "#/components/schemas/Order"}
               responses:
                 "200": {description: changed}
         components:
           schemas:
             Named:
               type: object
               required: [name]
               properties:
                 name: {type: string}
             Order:
               allOf:
                 - $ref: "#/components/schemas/Named"
                 - type: object
                   properties:
                     price: {type: number, exclusiveMinimum: 0}
                     size: {type: string, enum: [S, M, L]}
                     note: {type: [string, "null"]}
                     code: {type: string, minLength: 2}
         """;
   private static final String EXAMPLES = """
         apiVersion: mocks.microcks.io/v1alpha1
         kind: APIExamples
         operations:
           PATCH /pastry/{name}:
             not found:
               response:
                 status: "404"
             server error:
               response:
                 status: "500"
             no status:
               response:
                 status: ""
         """;
   private static final ReviewItemKey PRICE_AT_MINIMUM = key("Price at minimum");

   private final ContractValueConformance conformance = new ContractValueConformance();

   @ParameterizedTest(name = "{0} = [{1}] → {2} {3}")
   @CsvSource(delimiter = '|', nullValues = "NONE", value = {
         // AC-01: price passé de 0.01 à 0.10 → validation verte
         "request.body.price          | 0.10          | NONE            |",
         // AC-02: size passé à XL → « hors de l'enum S, M, L »
         "request.body.size           | XL            | OUT_OF_ENUM     | S, M, L",
         // AC-03: un champ obligatoire vidé → « champ obligatoire »
         "request.body.customer.email | ''            | REQUIRED_FIELD  |",
         "request.body.name           | '   '         | REQUIRED_FIELD  |",
         "request.parameters.name     | ''            | REQUIRED_FIELD  |",
         "request.body.description    | ''            | EMPTY_VALUE     |",
         "request.body.customer.phone | ''            | EMPTY_VALUE     |",
         "request.body.size           | '\"M\"'       | NONE            |",
         "request.body.price          | cheap         | WRONG_TYPE      | number",
         "request.body.price          | 0.001         | BELOW_MINIMUM   | 0.01",
         "request.body.price          | 1000          | ABOVE_MAXIMUM   | 999.99",
         "request.parameters.name     | E             | TOO_SHORT       | 2",
         "request.body.tags[0]        | eclair        | TOO_LONG        | 5",
         "request.body.code           | ab            | PATTERN_MISMATCH | ^[A-Z]{3}$",
         "request.body.customer.email | not-an-email  | FORMAT_MISMATCH | email",
         "request.body.note           | null          | NONE            |",
         "request.body.flavour        | vanilla       | NONE            |",
         "response.body.size          | XL            | OUT_OF_ENUM     | S, M, L",
         "request.body.label          | title         | NONE            |",
         "request.body.label          | name          | OUT_OF_ENUM     | example, title, description",
         "request.body.pet.name       | abcdef        | TOO_LONG        | 3",
         "request.body.pet.name       | abc           | NONE            |",
         "request.body.box.width      | 0             | BELOW_MINIMUM   | 1",
         "request.body.box.width      | ''            | REQUIRED_FIELD  |"})
   void holdsTheValueAgainstTheSchemaAtItsPath(String path, String value, ConformanceReason reason, String detail) {
      assertEquals(expected(reason, detail),
            conformance.judge(delivery(Optional.of(CONTRACT)), PRICE_AT_MINIMUM, new ValueEdit(path, value)));
   }

   @ParameterizedTest(name = "{0} = [{1}] → {2} {3} at {4}")
   @CsvSource(delimiter = '|', nullValues = "NONE", value = {
         "request.body.customer | '{\"email\": 5}' | WRONG_TYPE     | string | email",
         "request.body.customer | '{}'             | REQUIRED_FIELD |        | email"})
   void namesWhereUnderAnObjectTypedAsJsonTheConstraintBroke(String path, String value, ConformanceReason reason,
         String allowed, String location) {
      assertEquals(new ConformanceFindings(List.of(new ConformanceFinding(reason, allowed, location))),
            conformance.judge(delivery(Optional.of(CONTRACT)), PRICE_AT_MINIMUM, new ValueEdit(path, value)));
   }

   @ParameterizedTest(name = "{0}: {1} = [{2}] → {3}")
   @CsvSource(delimiter = '|', nullValues = "NONE", value = {
         "not found    | response.body.code   | 12      | NONE       |",
         "not found    | response.body.code   | many    | WRONG_TYPE | integer",
         "server error | response.body.reason | timeout | NONE       |",
         "server error | response.body.reason | crash   | OUT_OF_ENUM | timeout",
         "no status    | response.body.size   | XL      | OUT_OF_ENUM | S, M, L"})
   void readsTheResponseOfTheStatusOfTheExampleThenItsRangeThenTheDefault(String item, String path, String value,
         ConformanceReason reason, String detail) {
      ConformanceFindings found = conformance.judge(delivery(Optional.of(CONTRACT)), key(item),
            new ValueEdit(path, value));

      assertEquals(expected(reason, detail), found);
   }

   @ParameterizedTest(name = "OpenAPI 3.1: {0} = [{1}] → {2} {3}")
   @CsvSource(delimiter = '|', nullValues = "NONE", value = {"request.body.price | 0.10  | NONE            |",
         "request.body.price | cheap | WRONG_TYPE      | number", "request.body.price | 0     | BELOW_MINIMUM   | 0",
         "request.body.size  | XL    | OUT_OF_ENUM     | S, M, L", "request.body.note  | null  | NONE            |",
         "request.body.code  | A     | TOO_SHORT       | 2", "request.body.name  | ''    | REQUIRED_FIELD  |"})
   void holdsTheValueAgainstAnOpenApi31Schema(String path, String value, ConformanceReason reason, String detail) {
      assertEquals(expected(reason, detail),
            conformance.judge(delivery(Optional.of(CONTRACT_31)), PRICE_AT_MINIMUM, new ValueEdit(path, value)));
   }

   @ParameterizedTest(name = "without contract [{0}] → {1}")
   @CsvSource(delimiter = '|', nullValues = "NONE", value = {"XL | NONE", "'' | EMPTY_VALUE"})
   void withoutContractOnlyAnEmptiedValueIsRefused(String value, ConformanceReason reason) {
      assertEquals(expected(reason, ""),
            conformance.judge(delivery(Optional.empty()), PRICE_AT_MINIMUM, new ValueEdit("request.body.size", value)));
   }

   @Test
   void aContractReferringToAnotherDocumentRefusesTheValueItCannotCheck() {
      String external = CONTRACT.replace("schema: {$ref: \"#/components/schemas/Order\"}",
            "schema: {$ref: \"http://127.0.0.1:9/order.json\"}");

      assertEquals(expected(ConformanceReason.EXTERNAL_REFERENCE, "http://127.0.0.1:9/order.json"), conformance
            .judge(delivery(Optional.of(external)), PRICE_AT_MINIMUM, new ValueEdit("request.body.size", "\"M\"")));
      assertEquals(expected(ConformanceReason.EMPTY_VALUE, ""), conformance.judge(delivery(Optional.of("[: no yaml")),
            PRICE_AT_MINIMUM, new ValueEdit("request.body.size", "")));
   }

   /**
    * The probes of LocalOpenApiTest through this resolving reader: no request
    * reaches the server.
    */
   @ParameterizedTest
   @ValueSource(strings = {"A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "E", "EXV", "F",
         "G", "H", "I", "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json"})
   void noHostileContractReachesTheServer(String probe) throws IOException {
      AtomicInteger hits = new AtomicInteger();
      HttpServer server = HttpServer.create(new InetSocketAddress("127.0.0.1", 0), 0);
      server.createContext("/", exchange -> {
         hits.incrementAndGet();
         exchange.sendResponseHeaders(404, -1);
         exchange.close();
      });
      server.start();
      try (var stream = getClass()
            .getResourceAsStream("/openapi/hostile/" + (probe.contains(".") ? probe : probe + ".yaml"))) {
         String contract = new String(stream.readAllBytes(), StandardCharsets.UTF_8).replace("${server}",
               "http://127.0.0.1:" + server.getAddress().getPort());

         conformance.judge(delivery(Optional.of(contract)), PRICE_AT_MINIMUM,
               new ValueEdit("request.body.size", "\"M\""));

         assertEquals(0, hits.get(), probe);
      } finally {
         server.stop(0);
      }
   }

   private static ConformanceFindings expected(ConformanceReason reason, String detail) {
      return reason == null
            ? ConformanceFindings.none()
            : new ConformanceFindings(List.of(new ConformanceFinding(reason, detail)));
   }

   private static ReviewItemKey key(String itemName) {
      return new ReviewItemKey(new OperationKey("PATCH /pastry/{name}"), new ItemName(itemName));
   }

   private static ProposedDelivery delivery(Optional<String> contract) {
      return new ProposedDelivery(
            new ProposedContent(
                  new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                  new ProposedFiles(List.of(new ProposedFile("examples/api-pastry-2.0.examples.yaml", EXAMPLES))),
                  new CoverageReport(List.of())),
            contract.map(text -> new SourceContract("api-pastry-2.0.yaml", text)));
   }
}
