package io.github.qa.foundry.application.proposal.query;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.contract.api.ProposeContractLinksHandler;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.DeducedLinkView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.LinkParameterView;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The addition of links proposed to the contract (E3.7, E1.15): each link
 * deduced from traffic asked of the editor under its response, the links it
 * cannot write refused, the diff and the digest of the patched contract, and
 * the download only as previewed.
 */
class ContractLinksPatchTest {
   private static final ContractDocument CONTRACT = new ContractDocument("order-api-1.3.yaml", "openapi: 3.0.3\n");
   private static final DeducedLinkView ORDER = new DeducedLinkView("POST /orders", "201", "GET /orders/{orderId}",
         "getOrder", List.of(new LinkParameterView("orderId", "$response.body#/id")), 18);
   private static final DeducedLinkView CART = new DeducedLinkView("POST /orders", "201", "GET /carts/{cartId}",
         "getCart", List.of(new LinkParameterView("cartId", "$response.body#/cart")), 2);
   private static final DeducedLinkView UNNAMED = new DeducedLinkView("POST /orders", "201", "GET /items/{itemId}", "",
         List.of(new LinkParameterView("itemId", "$response.body#/item")), 1);

   private final List<List<ContractEdit>> asked = new ArrayList<>();

   @Test
   void eachLinkIsAskedUnderItsResponseWithWhereItIsDeducedFrom() {
      ContractLinksPatch patch = handler(this::addsOneLine).patch(CONTRACT, List.of(ORDER, UNNAMED));

      LinkAddition addition = (LinkAddition) asked.getFirst().getFirst();
      assertEquals(1, asked.getFirst().size());
      assertEquals(
            List.of("POST /orders", "201", "getOrder", "getOrder",
                  "Deduced by Foundry from 18 observed Location headers"),
            List.of(addition.site().operation().value(), addition.site().status(), addition.link().heading().name(),
                  addition.link().call().operation(), addition.link().heading().description()));
      assertEquals(Map.of("orderId", "$response.body#/id"), addition.link().call().parameters());
      ContractLinksPreview preview = patch.preview();
      assertEquals(List.of(ORDER), preview.links());
      assertEquals(List.of(UNNAMED), preview.refused());
      assertEquals(List.of("order-api-1.3.yaml", "1", "0", "2"),
            List.of(preview.file(), String.valueOf(preview.addedLines()), String.valueOf(preview.removedLines()),
                  String.valueOf(preview.diff().size())));
      assertEquals(ContractCorrections.digest("openapi: 3.0.3\n# 1\n"), preview.digest());
      assertEquals("openapi: 3.0.3\n# 1\n", patch.asPreviewed(CONTRACT.name(), preview.digest()));
      assertThrows(ContractLinksOutdated.class, () -> patch.asPreviewed(CONTRACT.name(), "0".repeat(64)));
   }

   @Test
   void aLinkTheEditorRefusesIsShownRefusedAndNoLinkLeavesTheContractAsItIs() {
      ContractLinksPatch refused = handler(
            (content, edits) -> new EditedContract(content + "# x\n", edits.subList(1, 2)))
            .patch(CONTRACT, List.of(ORDER, CART));
      ContractLinksPatch none = handler((content, edits) -> new EditedContract(content, edits)).patch(CONTRACT,
            List.of(ORDER));

      assertEquals(List.of(List.of(ORDER), List.of(CART)),
            List.of(refused.preview().links(), refused.preview().refused()));
      assertEquals(List.of(List.of(), List.of(ORDER), "", "0"), List.of(none.preview().links(),
            none.preview().refused(), none.preview().digest(), String.valueOf(none.preview().diff().size())));
      assertEquals(CONTRACT.content(), none.revised());
      ContractLinksOutdated outdated = assertThrows(ContractLinksOutdated.class,
            () -> none.asPreviewed(CONTRACT.name(), ""));
      assertEquals("order-api-1.3.yaml", outdated.contract());
   }

   @Test
   void aContractTheEditorCannotReadRefusesEveryLinkAndNoLinkAsksNothing() {
      ContractLinksPatch unreadable = handler((content, edits) -> {
         throw new ContractNotReadable();
      }).patch(CONTRACT, List.of(ORDER));
      ContractLinksPatch none = handler(this::addsOneLine).patch(CONTRACT, List.of());

      assertEquals(List.of(ORDER), unreadable.preview().refused());
      assertEquals(List.of("", "0", "0", ""),
            List.of(none.preview().file(), String.valueOf(none.preview().addedLines()),
                  String.valueOf(none.preview().removedLines()), none.preview().digest()));
      assertEquals(List.of(List.of(), List.of(), List.of()),
            List.of(none.preview().links(), none.preview().refused(), none.preview().diff()));
      assertEquals(CONTRACT.content(), none.revised());
      assertEquals(List.of(), asked);
   }

   private EditedContract addsOneLine(String content, List<ContractEdit> edits) {
      asked.add(edits);
      return new EditedContract(content + "# 1\n", List.of());
   }

   private static PreviewScenarioWorkflowsHandler handler(
         io.github.qa.foundry.application.contract.port.ContractEditor editor) {
      return new PreviewScenarioWorkflowsHandler(null, null, new ProposeContractLinksHandler(editor));
   }
}
