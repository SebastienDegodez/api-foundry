package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.AddedLink;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.contract.LinkCall;
import io.github.qa.foundry.domain.contract.LinkHeading;
import io.github.qa.foundry.domain.contract.LinkSite;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;

/**
 * A link deduced from traffic added to the contract (E3.7, E1.15): under the
 * {@code links} of the response, created with its key when the response has
 * none, with the indentation of the siblings and every other line as written;
 * refused when the place is not block YAML, the name is taken or the response
 * is not declared.
 */
class YamlLinkAdditionTest {
   private static final String HEAD = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";
   private static final String CREATED = HEAD + "paths:\n  /orders:\n    post:\n      responses:\n        \"201\":\n"
         + "          description: Created\n          content:\n            application/json:\n"
         + "              example:\n                id: ORD-1\n        \"400\":\n          description: Bad request\n";
   private static final String EXAMPLE = "                id: ORD-1\n";
   private static final String DESCRIPTION = "description: \"Deduced by Foundry from 18 observed Location headers\"\n";

   private final YamlContractEditor editor = new YamlContractEditor();

   @Test
   void addsTheLinksKeyAndTheLinkAfterTheResponseInSixLines() {
      EditedContract edited = editor.edit(CREATED, List.of(link("201", "getOrder", "orderId", "$response.body#/id")));

      assertEquals(CREATED.replace(EXAMPLE,
            EXAMPLE + "          links:\n            getOrder:\n              operationId: getOrder\n"
                  + "              parameters:\n                orderId: \"$response.body#/id\"\n              "
                  + DESCRIPTION),
            edited.revised());
      assertEquals(List.of(), edited.refused());
   }

   @Test
   void addsTheLinkAfterTheLinksTheResponseHasWithTheirIndentation() {
      String linked = CREATED.replace(EXAMPLE,
            EXAMPLE + "          links:\n              payOrder:\n                  operationId: payOrder\n");

      EditedContract edited = editor.edit(linked,
            List.of(link("201", "getOrder", "path.orderId", "$response.body#/id")));

      assertEquals(linked.replace("operationId: payOrder\n",
            "operationId: payOrder\n              getOrder:\n                  operationId: getOrder\n"
                  + "                  parameters:\n                      path.orderId: \"$response.body#/id\"\n"
                  + "                  " + DESCRIPTION),
            edited.revised());
   }

   @Test
   void writesAWordThatYamlWouldReadOtherwiseQuoted() {
      EditedContract edited = editor.edit(CREATED, List.of(link("400", "yes", "on", "plain")));

      assertEquals(
            CREATED + "          links:\n            \"yes\":\n              operationId: \"yes\"\n"
                  + "              parameters:\n                \"on\": plain\n              " + DESCRIPTION,
            edited.revised());
   }

   @Test
   void putsTheLinksOfOneResponseUnderOneKeyAndThoseOfAnotherUnderItsOwn() {
      EditedContract edited = editor.edit(CREATED,
            List.of(link("201", "getOrder", "orderId", "$response.body#/id"),
                  link("400", "getError", "code", "$response.body#/code"),
                  link("201", "payOrder", "orderId", "$response.body#/id")));

      assertEquals(List.of(), edited.refused());
      assertEquals(CREATED.replace(EXAMPLE,
            EXAMPLE + "          links:\n" + entry("getOrder", "orderId", "$response.body#/id")
                  + entry("payOrder", "orderId", "$response.body#/id"))
            + "          links:\n" + entry("getError", "code", "$response.body#/code"), edited.revised());
   }

   @Test
   void putsTwoLinksAfterTheLinksTheResponseHasInPlanningOrder() {
      String linked = CREATED.replace(EXAMPLE,
            EXAMPLE + "          links:\n            readOrder:\n              operationId: readOrder\n");

      EditedContract edited = editor.edit(linked, List.of(link("201", "getOrder", "orderId", "$response.body#/id"),
            link("201", "payOrder", "orderId", "$response.body#/id")));

      assertEquals(linked.replace("operationId: readOrder\n", "operationId: readOrder\n"
            + entry("getOrder", "orderId", "$response.body#/id") + entry("payOrder", "orderId", "$response.body#/id")),
            edited.revised());
   }

   @Test
   void refusesAResponseWrittenAsAReferenceItsLinksWouldBeIgnored() {
      String shared = CREATED.replace("          description: Bad request\n",
            "          $ref: '#/components/responses/BadRequest'\n")
            + "components:\n  responses:\n    BadRequest:\n      description: Bad request\n";
      ContractEdit onReference = link("400", "getError", "code", "$response.body#/code");

      assertEquals(new EditedContract(shared, List.of(onReference)), editor.edit(shared, List.of(onReference)));
   }

   private static String entry(String name, String parameter, String expression) {
      return "            " + name + ":\n              operationId: " + name + "\n              parameters:\n"
            + "                " + parameter + ": \"" + expression + "\"\n              " + DESCRIPTION;
   }

   @Test
   void refusesATakenNameASecondAdditionAMissingResponseAndLinksNotInBlockYaml() {
      String taken = CREATED.replace(EXAMPLE,
            EXAMPLE + "          links:\n            getOrder:\n              operationId: getOrder\n");
      String flow = CREATED.replace(EXAMPLE, EXAMPLE + "          links: {getOrder: {operationId: getOrder}}\n");
      String empty = CREATED.replace("        \"400\":\n          description: Bad request\n", "        \"400\": {}\n");
      ContractEdit getOrder = link("201", "getOrder", "orderId", "$response.body#/id");
      ContractEdit twice = link("201", "getOrder", "orderId", "$response.body#/ref");
      ContractEdit missing = link("404", "getOrder", "orderId", "$response.body#/id");
      ContractEdit elsewhere = new LinkAddition(new LinkSite(new OperationKey("GET /orders"), "200"),
            ((LinkAddition) getOrder).link());
      ContractEdit onEmpty = link("400", "getOrder", "orderId", "$response.body#/id");

      assertEquals(new EditedContract(taken, List.of(getOrder)), editor.edit(taken, List.of(getOrder)));
      assertEquals(new EditedContract(flow, List.of(getOrder)), editor.edit(flow, List.of(getOrder)));
      assertEquals(List.of(twice, missing, elsewhere),
            editor.edit(CREATED, List.of(getOrder, twice, missing, elsewhere)).refused());
      assertEquals(new EditedContract(empty, List.of(onEmpty)), editor.edit(empty, List.of(onEmpty)));
   }

   private static LinkAddition link(String status, String name, String parameter, String expression) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      parameters.put(parameter, expression);
      return new LinkAddition(new LinkSite(new OperationKey("POST /orders"), status),
            new AddedLink(new LinkHeading(name, "Deduced by Foundry from 18 observed Location headers"),
                  new LinkCall(name, parameters)));
   }
}
