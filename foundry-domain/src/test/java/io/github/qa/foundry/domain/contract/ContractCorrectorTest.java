package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The rules of the corrected version of a contract (E1.9, E1.15) that the
 * acceptance scenarios do not pin down: how close a component must be to
 * replace a reference, an operation that declared a client error since the
 * audit, an edit the editor refused, and the invariants of the edits.
 */
class ContractCorrectorTest {
   private static final Site POST_ORDERS = Site.operation(new OperationKey("POST /orders"));
   private static final RuleCitation REFERENCES = citation("audit.references", RuleFamily.VALIDITY);
   private static final RuleCitation ERROR_RESPONSES = citation("audit.error-responses", RuleFamily.ERROR_RESPONSES);

   @ParameterizedTest
   @CsvSource({"Adress,Address,1", "Address,Address,0", "Ordre,Order,2", "'',Order,5", "Order,'',5",
         "Parcel,Address,6"})
   void countsTheLettersBetweenTwoSpellings(String from, String to, int letters) {
      assertEquals(letters, new SpellingDistance(from, to).letters());
   }

   @Test
   void replacesAReferenceOnlyByTheOneComponentOfItsKindAtMostTwoLettersAway() {
      ContractReferences references = new ContractReferences(List.of(),
            Set.of("#/components/schemas/Address", "#/components/schemas/Address/properties",
                  "#/components/responses/Adres", "#/components/schemas/Order", "#/components/schemas/Orders",
                  "#/components/schemas/Ordre"));

      assertEquals(Optional.of("#/components/schemas/Address"),
            references.closestDeclared("#/components/schemas/Adress"));
      assertEquals(Optional.of("#/components/schemas/Order"), references.closestDeclared("#/components/schemas/Oder"));
      assertEquals(Optional.empty(), references.closestDeclared("#/components/schemas/Orderz"));
      assertEquals(Optional.empty(), references.closestDeclared("#/components/schemas/Parcel"));
      assertEquals(Optional.empty(), references.closestDeclared("#/components/schemas/Ordrr"));
   }

   @Test
   void neverWeighsAPointerOfAnotherKindOrNestedInAComponent() {
      ContractReferences references = new ContractReferences(List.of(),
            Set.of("#/components/schemas/Address", "#/components/schema/Adress", "#/components/schemas/Adr/ess"));

      assertEquals(Optional.of("#/components/schemas/Address"),
            references.closestDeclared("#/components/schemas/Adress"));
   }

   @Test
   void neverWeighsAPointerLongerThan256Characters() {
      String longName = "#/components/schemas/" + "A".repeat(235);
      ContractReferences references = new ContractReferences(List.of(), Set.of(longName));

      assertEquals(Optional.of(longName),
            references.closestDeclared(longName.substring(0, longName.length() - 1) + "B"));
      assertEquals(Optional.empty(), references.closestDeclared(longName + "B"));
   }

   @Test
   void twoLettersAwayIsCloseEnoughAndThreeIsNot() {
      ContractReferences references = new ContractReferences(List.of(), Set.of("#/components/schemas/Address"));

      assertEquals(Optional.of("#/components/schemas/Address"),
            references.closestDeclared("#/components/schemas/Adres"));
      assertEquals(Optional.empty(), references.closestDeclared("#/components/schemas/Addr"));
   }

   @Test
   void leavesAnOperationThatDeclaredAClientErrorSinceTheAudit() {
      ContractOutline now = outline(
            List.of(new DeclaredResponse("201", ResponseBody.NONE), new DeclaredResponse("4XX", ResponseBody.NONE)),
            List.of());

      CorrectionPlan plan = new ContractCorrector(now).plan(new Findings(List.of(missingErrorResponse())));

      assertEquals(List.of(CorrectionOutcome.CONTRACT_CHANGED),
            plan.values().stream().map(correction -> correction.verdict().outcome()).toList());
      assertEquals(List.of(), plan.edits());
   }

   @Test
   void anEditTheEditorRefusedLeavesItsFindingAsItIs() {
      ContractOutline now = outline(List.of(new DeclaredResponse("201", ResponseBody.NONE)),
            List.of(new Reference("#/components/schemas/Adress", Location.of(POST_ORDERS, 20))));
      Finding reference = new Finding(REFERENCES, new Observation(FindingArguments.of("#/components/schemas/Adress"),
            Locations.of(Location.of(POST_ORDERS, 20))));
      CorrectionPlan plan = new ContractCorrector(now).plan(new Findings(List.of(reference, missingErrorResponse())));

      CorrectionPlan applied = plan.refusing(List.of(plan.edits().getLast()));

      assertEquals(2, plan.corrected());
      assertEquals(1, applied.corrected());
      assertEquals(List.of("corrected", "layout-not-supported"),
            applied.values().stream().map(correction -> correction.verdict().outcome().identifier()).toList());
      assertEquals(List.of(plan.edits().getFirst()), applied.edits());
   }

   @Test
   void anEditIsTheOneOfACorrectedFindingAndChangesSomething() {
      Reference written = new Reference("#/components/schemas/Order", Location.of(POST_ORDERS, 20));

      assertThrows(IllegalArgumentException.class, () -> new ReferenceReplacement(written, written.target()));
      assertThrows(IllegalArgumentException.class, () -> new ReferenceReplacement(written, " "));
      assertThrows(IllegalArgumentException.class,
            () -> new CorrectionVerdict(CorrectionOutcome.CORRECTED, Optional.empty()));
      assertThrows(IllegalArgumentException.class, () -> new CorrectionVerdict(CorrectionOutcome.CONTRACT_CHANGED,
            Optional.of(new ResponseAddition(Location.of(POST_ORDERS, 8), AddedResponse.BAD_REQUEST))));
      assertThrows(IllegalArgumentException.class, () -> new AddedResponse("400", " "));
      assertThrows(IllegalArgumentException.class, () -> new AddedResponse(" ", "Bad request"));
      assertEquals(new Line(20), new ReferenceReplacement(written, "#/components/schemas/Orders").line());
   }

   private static Finding missingErrorResponse() {
      return new Finding(ERROR_RESPONSES,
            new Observation(FindingArguments.none(), Locations.of(Location.of(POST_ORDERS, 8))));
   }

   private static ContractOutline outline(List<DeclaredResponse> responses, List<Reference> references) {
      return new ContractOutline(ApiIdentity.of("Order API", "1.3"),
            new OutlineBody(
                  new OperationOutlines(
                        List.of(new OperationOutline(Location.of(POST_ORDERS, 8), new DeclaredResponses(responses)))),
                  new ContractTerms(new ContractReferences(references, Set.of("#/components/schemas/Address")),
                        new PropertyNames(List.of()))));
   }

   private static RuleCitation citation(String rule, RuleFamily family) {
      return new RuleCitation(new RuleDescriptor(new RuleIdentity(rule, 1), family), RuleLevel.ERROR);
   }
}
