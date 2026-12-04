package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLink;
import io.github.qa.foundry.domain.design.DeclaredParameter;
import io.github.qa.foundry.domain.design.EnumeratedField;
import io.github.qa.foundry.domain.design.LinkParameter;
import io.github.qa.foundry.domain.design.LinkTarget;
import io.github.qa.foundry.domain.design.NamedExample;
import io.github.qa.foundry.domain.design.ParameterPlace;
import io.github.qa.foundry.domain.design.SuccessStatus;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperation;
import io.github.qa.foundry.domain.design.WorkflowSource;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * What an Arazzo workflow reads of an OpenAPI contract through swagger-parser
 * (E3.2, E3.4), on the reference Order API 1.3 and on hostile contracts.
 */
class SwaggerWorkflowContractsTest {
   private static final Path REFERENCE = Path.of("src/test/resources/reference/arazzo-order-flow/order-api-1.3.yaml");

   private final SwaggerWorkflowContracts contracts = new SwaggerWorkflowContracts();

   @Test
   void readsTheOperationsTheirSuccessTheirEnumerationsTheirLinksAndTheirNamedExamples() throws IOException {
      WorkflowContract contract = contracts
            .read(new ContractDocument("order-api-1.3.yaml", Files.readString(REFERENCE)));

      assertEquals(new WorkflowSource("order-api", "../order-api-1.3.yaml"), contract.source());
      assertEquals(
            List.of("POST /orders", "GET /orders/{orderId}", "POST /orders/{orderId}/payments",
                  "GET /payments/{paymentId}"),
            contract.operations().operations().stream().map(operation -> operation.key().value()).toList());
      WorkflowOperation create = operation(contract, "POST /orders");
      assertEquals(Optional.of("createOrder"), create.facts().address().identifier());
      assertEquals(Optional.of(new SuccessStatus(201)), create.facts().behaviour().answer().success());
      assertEquals(List.of(new EnumeratedField("status", List.of("CREATED", "PAID", "CANCELLED"))),
            create.facts().behaviour().answer().terms().fields().fields());
      assertEquals(
            List.of(
                  new ContractLink(new LinkTarget(Optional.of("payOrder"), Optional.empty()),
                        List.of(new LinkParameter("orderId", "$response.body#/id"))),
                  new ContractLink(new LinkTarget(Optional.of("getOrder"), Optional.empty()),
                        List.of(new LinkParameter("orderId", "$response.body#/id")))),
            create.facts().behaviour().answer().terms().links().links());
      WorkflowOperation read = operation(contract, "GET /orders/{orderId}");
      assertEquals(List.of(new DeclaredParameter("orderId", ParameterPlace.PATH)),
            read.facts().address().parameters().parameters());
      List<NamedExample> readings = read.facts().behaviour().examples().examples();
      assertEquals(List.of("commande-en-attente", "autre-commande", "commande-payee"),
            readings.stream().map(NamedExample::name).toList());
      assertEquals(Map.of("orderId", "ORD-999999"), readings.get(1).scalars().parameters());
      assertEquals(Map.of("/id", "ORD-999999", "/status", "PAID"), readings.get(1).scalars().body());
   }

   @Test
   void aLocalOperationRefNamesItsOperationAndAPathParameterOfThePathIsDeclared() {
      WorkflowContract contract = contracts.read(new ContractDocument("api.yaml", """
            openapi: 3.0.3
            info: {title: "Shop / API !", version: "1.0"}
            paths:
              /carts:
                post:
                  responses:
                    "201":
                      description: created
                      links:
                        read:
                          operationRef: "#/paths/~1carts~1{cartId}/get"
                          parameters: {path.cartId: "$response.header.Location"}
              /carts/{cartId}:
                parameters:
                  - {name: cartId, in: path, required: true, schema: {type: string}}
                get:
                  responses:
                    default: {description: any}
            """));

      assertEquals("shop-api", contract.source().name());
      assertEquals(
            List.of(new ContractLink(
                  new LinkTarget(Optional.empty(), Optional.of(new OperationKey("GET /carts/{cartId}"))),
                  List.of(new LinkParameter("path.cartId", "$response.header.Location")))),
            operation(contract, "POST /carts").facts().behaviour().answer().terms().links().links());
      WorkflowOperation read = operation(contract, "GET /carts/{cartId}");
      assertEquals(Optional.empty(), read.facts().behaviour().answer().success());
      assertEquals(List.of(new DeclaredParameter("cartId", ParameterPlace.PATH)),
            read.facts().address().parameters().parameters());
   }

   @Test
   void aDocumentThatIsNoOpenApi3IsNotSupported() {
      assertThrows(ContractNotSupported.class, () -> contracts
            .read(new ContractDocument("api.yaml", "asyncapi: 2.6.0\ninfo: {title: A, version: '1'}\n")));
      assertThrows(ContractNotSupported.class, () -> contracts.read(new ContractDocument("api.yaml", "[: not yaml")));
   }

   @Test
   void aHostileContractIsReadWithinItsBounds() {
      String examples = IntStream.range(0, 60)
            .mapToObj(index -> "                e" + index + ":\n                  value: {id: X" + index + "}")
            .collect(Collectors.joining("\n"));
      String paths = IntStream.range(0, 600)
            .mapToObj(
                  index -> "  /p" + index + ":\n    get:\n      responses:\n" + "        \"200\": {description: ok}")
            .collect(Collectors.joining("\n"));
      WorkflowContract contract = contracts.read(new ContractDocument("api.yaml", """
            openapi: 3.0.3
            info: {title: Wide, version: "1.0"}
            paths:
              /items:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/json:
                          examples:
            %s
            %s
            """.formatted(examples, paths)));

      assertEquals(SwaggerWorkflowContracts.MOST_OPERATIONS, contract.operations().operations().size());
      List<NamedExample> read = operation(contract, "GET /items").facts().behaviour().examples().examples();
      assertEquals(SwaggerWorkflowContracts.MOST_EXAMPLES, read.size());
      assertEquals("e49", read.getLast().name());
   }

   @Test
   void aDeepOrWideExampleKeepsItsFirstScalarsOnly() {
      String deep = "{a: ".repeat(30) + "1" + "}".repeat(30);
      String wide = IntStream.range(0, 300).mapToObj(index -> "f" + index + ": " + index)
            .collect(Collectors.joining(", ", "{", "}"));
      WorkflowContract contract = contracts.read(new ContractDocument("api.yaml", """
            openapi: 3.0.3
            info: {title: Wide, version: "1.0"}
            paths:
              /items:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/json:
                          examples:
                            deep:
                              value: %s
                            wide:
                              value: %s
            """.formatted(deep, wide)));

      List<NamedExample> read = operation(contract, "GET /items").facts().behaviour().examples().examples();
      assertEquals(Map.of(), read.get(0).scalars().body());
      assertEquals(SwaggerWorkflowContracts.MOST_SCALARS, read.get(1).scalars().body().size());
   }

   private static WorkflowOperation operation(WorkflowContract contract, String key) {
      return contract.operations().operations().stream().filter(operation -> operation.key().value().equals(key))
            .findFirst().orElseThrow();
   }
}
