package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.AddedResponse;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.contract.ReferenceReplacement;
import io.github.qa.foundry.domain.contract.ResponseAddition;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The YAML editor of the minimal patch (E1.15): line endings, final line
 * ending, key quotes and indentation of the siblings, and the places it refuses
 * because they are not written in block YAML or no longer hold what the audit
 * saw.
 */
class YamlContractEditorTest {
   private static final Site POST_ORDERS = Site.operation(new OperationKey("POST /orders"));
   private static final String HEAD = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";

   private final YamlContractEditor editor = new YamlContractEditor();

   @Test
   void keepsWindowsLineEndingsAndAMissingFinalLineEnding() {
      String contract = (HEAD + "paths:\n  /orders:\n    post:\n      responses:\n        \"201\":\n"
            + "          description: Created").replace("\n", "\r\n");

      EditedContract edited = editor.edit(contract, List.of(addition(7)));

      assertEquals(contract + "\r\n        \"400\":\r\n          description: Bad request", edited.revised());
      assertEquals(List.of(), edited.refused());
   }

   @Test
   void writesThePlainKeysAndTheIndentationOfTheSiblings() {
      String contract = HEAD + "paths:\n  /orders:\n    post:\n      responses:\n          201:\n"
            + "              description: |\n                Created,\n                with its number\n"
            + "    get:\n      responses: {}\n";

      EditedContract edited = editor.edit(contract, List.of(addition(7)));

      assertEquals(contract.replace("with its number\n",
            "with its number\n          400:\n              description: Bad request\n"), edited.revised());
   }

   @Test
   void replacesAReferenceInAJsonContractButRefusesToAddAResponseThere() {
      String contract = """
            {"openapi": "3.0.3", "info": {"title": "Order API", "version": "1.3"},
             "paths": {"/orders": {
               "post": {"responses": {"201": {"$ref": "#/components/responses/Creatd"}}}}},
             "components": {"responses": {"Created": {"description": "Created"}}}}
            """;
      ContractEdit replacement = new ReferenceReplacement(
            new Reference("#/components/responses/Creatd", Location.of(POST_ORDERS, 3)),
            "#/components/responses/Created");
      ContractEdit addition = addition(3);

      EditedContract edited = editor.edit(contract, List.of(replacement, addition));

      assertEquals(contract.replace("Creatd", "Created"), edited.revised());
      assertEquals(List.of(addition), edited.refused());
   }

   @Test
   void refusesResponsesWrittenAsAFlowMapping() {
      String contract = HEAD + "paths:\n  /orders:\n    post:\n      responses: {'201': {description: Created}}\n";
      ContractEdit addition = addition(7);

      EditedContract edited = editor.edit(contract, List.of(addition));

      assertEquals(contract, edited.revised());
      assertEquals(List.of(addition), edited.refused());
   }

   @Test
   void refusesAReferenceNoLongerWrittenAtItsLine() {
      String contract = HEAD + "paths:\n  /orders:\n    post:\n      requestBody:\n        content:\n"
            + "          application/json:\n            schema:\n              $ref: '#/components/schemas/Adress'\n"
            + "      responses:\n        '201':\n          description: Created\n";
      ContractEdit moved = new ReferenceReplacement(
            new Reference("#/components/schemas/Adress", Location.of(POST_ORDERS, 3)), "#/components/schemas/Address");
      ContractEdit operationMoved = addition(3);

      EditedContract edited = editor.edit(contract, List.of(moved, operationMoved));

      assertEquals(contract, edited.revised());
      assertEquals(List.of(moved, operationMoved), edited.refused());
   }

   @Test
   void refusesATextNoAuditCouldRead() {
      assertThrows(ContractNotReadable.class, () -> editor.edit("swagger: '2.0'\n", List.of()));
   }

   private static ContractEdit addition(int line) {
      return new ResponseAddition(Location.of(POST_ORDERS, line), AddedResponse.BAD_REQUEST);
   }
}
