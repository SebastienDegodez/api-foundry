package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.AddedOperation;
import io.github.qa.foundry.domain.contract.AddedResponse;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.DepartedField;
import io.github.qa.foundry.domain.contract.EnumExtension;
import io.github.qa.foundry.domain.contract.FieldPlace;
import io.github.qa.foundry.domain.contract.FieldTrail;
import io.github.qa.foundry.domain.contract.OperationAddition;
import io.github.qa.foundry.domain.contract.RequiredRelease;
import io.github.qa.foundry.domain.contract.StatusDeclaration;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The minimal patch that brings a contract in line with its traffic (E2.10,
 * E2.13): a value at the end of an enumeration, a name out of a required list,
 * a response, an operation; found down the schemas through local references,
 * every other line kept byte for byte, and the places it refuses.
 */
class TrafficEditsTest {
   private static final String HEAD = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";
   private static final String CONTRACT = HEAD + """
         paths:
           /orders:
             post:
               requestBody:
                 content:
                   application/json:
                     schema:
                       $ref: '#/components/schemas/NewOrder'
               responses:
                 "201":
                   description: Created
                   content:
                     application/json:
                       schema:
                         $ref: '#/components/schemas/Order'
           /orders/{orderId}:
             get:
               responses:
                 "200":
                   description: An order
         components:
           schemas:
             NewOrder:
               type: object
               required:
                 - customer
               properties:
                 customer:
                   $ref: '#/components/schemas/Customer'
             Customer:
               type: object
               required:
                 - id
                 - email
               properties:
                 id:
                   type: string
                 email:
                   type: string
             Order:
               type: object
               properties:
                 status:
                   type: string
                   enum:
                     - PENDING
                     - PAID # the last one
         """;

   private final YamlContractEditor editor = new YamlContractEditor();

   @Test
   void addsTheValuesAtTheEndOfABlockEnumeration() {
      EditedContract edited = edit(CONTRACT,
            new EnumExtension(field("201", "status"), List.of("\"SHIPPED\"", "\"ON HOLD\"", "\"yes\"", "3")));

      assertEquals(
            CONTRACT.replace("- PAID # the last one\n",
                  "- PAID # the last one\n"
                        + "            - SHIPPED\n            - \"ON HOLD\"\n            - \"yes\"\n            - 3\n"),
            edited.revised());
      assertEquals(List.of(), edited.refused());
   }

   @Test
   void addsAValueInsideAFlowEnumerationOnOneLine() {
      String contract = CONTRACT.replace("enum:\n            - PENDING\n            - PAID # the last one\n",
            "enum: [PENDING, PAID ]   # the states\n");

      assertEquals(contract.replace("[PENDING, PAID ]", "[PENDING, PAID, SHIPPED]"),
            edit(contract, new EnumExtension(field("201", "status"), List.of("\"SHIPPED\""))).revised());
      String empty = contract.replace("[PENDING, PAID ]", "[]");
      assertEquals(contract.replace("[PENDING, PAID ]", "[SHIPPED]"),
            edit(empty, new EnumExtension(field("201", "status"), List.of("\"SHIPPED\""))).revised());
   }

   @Test
   void releasesARequiredNameFoundThroughTheReferences() {
      EditedContract edited = edit(CONTRACT, new RequiredRelease(field("request", "customer", "email")));

      assertEquals(CONTRACT.replace("        - id\n        - email\n", "        - id\n"), edited.revised());
   }

   @Test
   void releasesTheOnlyRequiredNameAsAnEmptyList() {
      EditedContract edited = edit(CONTRACT, new RequiredRelease(field("request", "customer")));

      assertEquals(CONTRACT.replace("      required:\n        - customer\n", "      required: []\n"), edited.revised());
   }

   @Test
   void releasesANameOfAFlowList() {
      String contract = CONTRACT.replace("required:\n        - id\n        - email\n",
            "required: [id, email, phone]\n");

      assertEquals(contract.replace("[id, email, phone]", "[id, phone]"),
            edit(contract, new RequiredRelease(field("request", "customer", "email"))).revised());
   }

   @Test
   void declaresAStatusAfterTheLastResponse() {
      EditedContract edited = edit(CONTRACT,
            new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("202", "Observed response")));

      assertEquals(CONTRACT.replace("                $ref: '#/components/schemas/Order'\n",
            "                $ref: '#/components/schemas/Order'\n        \"202\":\n"
                  + "          description: Observed response\n"),
            edited.revised());
   }

   @Test
   void addsAnOperationWithItsPathItemOrUnderItsPath() {
      OperationAddition history = new OperationAddition(new OperationKey("GET /orders/{orderId}/history"),
            new AddedOperation(List.of("orderId"), new AddedResponse("200", "Observed response")));
      OperationAddition delete = new OperationAddition(new OperationKey("DELETE /orders/{orderId}"),
            new AddedOperation(List.of("orderId"), new AddedResponse("204", "Observed response")));

      EditedContract edited = edit(CONTRACT, history, delete);

      String operation = """
                  parameters:
                    - name: orderId
                      in: path
                      required: true
                      schema:
                        type: string
                  responses:
            """;
      assertEquals(CONTRACT.replace("          description: An order\n",
            "          description: An order\n" + "    delete:\n" + operation
                  + "        \"204\":\n          description: Observed response\n"
                  + "  /orders/{orderId}/history:\n    get:\n" + operation
                  + "        \"200\":\n          description: Observed response\n"),
            edited.revised());
      assertEquals(List.of(), edited.refused());
   }

   @Test
   void addsAnOperationWithoutPathParameter() {
      OperationAddition health = new OperationAddition(new OperationKey("GET /health"),
            new AddedOperation(List.of(), new AddedResponse("200", "Observed response")));

      assertEquals(CONTRACT.replace("          description: An order\n", "          description: An order\n"
            + "  /health:\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n"),
            edit(CONTRACT, health).revised());
   }

   // The enumeration, the response and the operations all end after the same
   // line: the deepest change comes first, as YAML nests it, whatever the order
   // of the edits; two operations of one new path share one path item
   @Test
   void nestsTheChangesThatEndAfterTheSameLine() {
      String inline = HEAD + """
            paths:
              /orders:
                post:
                  responses:
                    "201":
                      description: Created
                      content:
                        application/json:
                          schema:
                            type: object
                            properties:
                              status:
                                type: string
                                enum:
                                  - PENDING
                                  - PAID
            """;
      List<ContractEdit> edits = List.of(
            new OperationAddition(new OperationKey("GET /health"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("202", "Observed response")),
            new OperationAddition(new OperationKey("GET /orders"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))),
            new EnumExtension(field("201", "status"), List.of("\"SHIPPED\"")),
            new OperationAddition(new OperationKey("POST /health"),
                  new AddedOperation(List.of(), new AddedResponse("201", "Observed response"))),
            new OperationAddition(new OperationKey("GET /health"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))));

      EditedContract edited = editor.edit(inline, edits);

      assertEquals(inline + """
                                  - SHIPPED
                    "202":
                      description: Observed response
                get:
                  responses:
                    "200":
                      description: Observed response
              /health:
                get:
                  responses:
                    "200":
                      description: Observed response
                post:
                  responses:
                    "201":
                      description: Observed response
            """, edited.revised());
      assertEquals(List.of(edits.getLast()), edited.refused());
   }

   // A response and a new operation after the last operation of the last path
   @Test
   void declaresTheStatusOfTheLastOperationBeforeTheNewPathItem() {
      EditedContract edited = edit(CONTRACT,
            new OperationAddition(new OperationKey("GET /health"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("GET /orders/{orderId}"),
                  new AddedResponse("404", "Observed response")));

      assertEquals(CONTRACT.replace("          description: An order\n",
            "          description: An order\n        \"404\":\n          description: Observed response\n"
                  + "  /health:\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n"),
            edited.revised());
      assertEquals(List.of(), edited.refused());
   }

   @Test
   void refusesWhatIsAlreadyDeclaredOrNotFound() {
      List<ContractEdit> edits = List.of(
            new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("201", "Observed response")),
            new OperationAddition(new OperationKey("GET /orders/{orderId}"),
                  new AddedOperation(List.of("orderId"), new AddedResponse("200", "Observed response"))),
            new OperationAddition(new OperationKey("GET orders"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))),
            new OperationAddition(new OperationKey("GET"),
                  new AddedOperation(List.of(), new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("PUT /orders"), new AddedResponse("202", "Observed response")),
            new StatusDeclaration(new OperationKey("PUT"), new AddedResponse("202", "Observed response")),
            new EnumExtension(field("201", "total"), List.of("\"X\"")),
            new EnumExtension(field("201", "status"), List.of("{\"a\":1}")),
            new EnumExtension(field("201", "status"), List.of("not json")),
            new EnumExtension(field("404", "status"), List.of("\"X\"")),
            new EnumExtension(new DepartedField(new OperationKey("POST /orders"),
                  new FieldPlace("201", new FieldTrail("header", List.of("status")))), List.of("\"X\"")),
            new RequiredRelease(field("request", "customer", "phone")), new RequiredRelease(field("request")),
            new RequiredRelease(field("201", "status")));

      EditedContract edited = editor.edit(CONTRACT, edits);

      assertEquals(CONTRACT, edited.revised());
      assertEquals(edits, edited.refused());
   }

   @Test
   void refusesAFlowListOnSeveralLinesAndAnEnumerationThroughAnAlias() {
      String several = CONTRACT.replace("enum:\n            - PENDING\n            - PAID # the last one\n",
            "enum: [PENDING,\n              PAID]\n");
      assertEquals(List.of(new EnumExtension(field("201", "status"), List.of("\"SHIPPED\""))),
            edit(several, new EnumExtension(field("201", "status"), List.of("\"SHIPPED\""))).refused());
      String quoted = CONTRACT.replace("required:\n        - id\n        - email\n", "required: [id, \"email\"]\n");
      assertEquals(quoted.replace("[id, \"email\"]", "[id]"),
            edit(quoted, new RequiredRelease(field("request", "customer", "email"))).revised());
      String aliased = CONTRACT
            .replace("enum:\n            - PENDING\n            - PAID # the last one\n", "enum: *states\n")
            .replace("          type: string\n        email:\n",
                  "          type: string\n          enum: &states\n            - PENDING\n        email:\n");
      assertEquals(1, edit(aliased, new EnumExtension(field("201", "status"), List.of("\"X\""))).refused().size());
   }

   @Test
   void followsAtMostSixteenReferences() {
      String chain = IntStream.range(0, 17)
            .mapToObj(index -> "    Hop" + index + ":\n      $ref: '#/components/schemas/Hop" + (index + 1) + "'\n")
            .collect(Collectors.joining()) + "    Hop17:\n      $ref: '#/components/schemas/Order'\n";
      String far = CONTRACT.replace("$ref: '#/components/schemas/Order'", "$ref: '#/components/schemas/Hop0'")
            .replace("  schemas:\n", "  schemas:\n" + chain);
      String near = CONTRACT.replace("$ref: '#/components/schemas/Order'", "$ref: '#/components/schemas/Hop2'")
            .replace("  schemas:\n",
                  "  schemas:\n" + chain.replace("Hop17'", "Hop3'").replace(
                        "Hop3:\n      $ref: " + "'#/components/schemas/Hop4'",
                        "Hop3:\n      $ref: '#/components/schemas/Order'"));

      assertEquals(1, edit(far, new EnumExtension(field("201", "status"), List.of("\"S\""))).refused().size());
      assertEquals(List.of(), edit(near, new EnumExtension(field("201", "status"), List.of("\"S\""))).refused());
      assertEquals(1, edit(CONTRACT.replace("'#/components/schemas/Order'", "'other.yaml#/Order'"),
            new EnumExtension(field("201", "status"), List.of("\"S\""))).refused().size());
   }

   @Test
   void writesAValueAsYamlReadsIt() {
      assertEquals(Optional.of("SHIPPED"), TrafficEdits.yaml("\"SHIPPED\""));
      assertEquals(Optional.of("\"null\""), TrafficEdits.yaml("\"null\""));
      assertEquals(Optional.of("\"12\""), TrafficEdits.yaml("\"12\""));
      assertEquals(Optional.of("\"a: b\""), TrafficEdits.yaml("\"a: b\""));
      assertEquals(Optional.of("true"), TrafficEdits.yaml("true"));
      assertEquals(Optional.of("1.5"), TrafficEdits.yaml("1.5"));
      assertEquals(Optional.empty(), TrafficEdits.yaml("[1]"));
      assertEquals(Optional.empty(), TrafficEdits.yaml(""));
   }

   private EditedContract edit(String contract, ContractEdit... edits) {
      return editor.edit(contract, Arrays.asList(edits));
   }

   private static DepartedField field(String part, String... names) {
      return new DepartedField(new OperationKey("POST /orders"),
            new FieldPlace(part, new FieldTrail("body", List.of(names))));
   }
}
