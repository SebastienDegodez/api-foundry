package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * What one operation may spend (§11 Données, cost): places, characters; what
 * goes beyond is not added, never refused, and counted. And the parameters a
 * consolidated document never names.
 */
class InferenceBudgetTest {
   private final Omissions omissions = new Omissions();

   @Test
   void atMostFourHundredPlacesPerOperationTheOthersCounted() {
      InferenceBudget budget = new InferenceBudget(new DocumentBudget(omissions));

      assertEquals(InferenceBudget.PLACES,
            IntStream.range(0, InferenceBudget.PLACES + 5).filter(index -> budget.place()).count());
      assertFalse(budget.place());
      assertEquals(Map.of(Omission.FIELD, 6), omissions.made());
   }

   @Test
   void atMostFourThousandPlacesForAllTheOperationsOfADocumentTheOthersCounted() {
      DocumentBudget document = new DocumentBudget(omissions);
      int operations = DocumentBudget.PLACES / InferenceBudget.PLACES;

      long taken = IntStream.range(0, operations + 1).mapToObj(operation -> new InferenceBudget(document))
            .mapToLong(budget -> IntStream.range(0, InferenceBudget.PLACES).filter(index -> budget.place()).count())
            .sum();

      assertEquals(DocumentBudget.PLACES, taken);
      assertEquals(Map.of(Omission.FIELD, InferenceBudget.PLACES), omissions.made());
   }

   @Test
   void atMostTwoMebibytesOfBodyTextPerOperationTheOthersCounted() {
      InferenceBudget budget = new InferenceBudget(new DocumentBudget(omissions));
      String mebibyte = "a".repeat(1_048_576);

      assertEquals(2, IntStream.range(0, 3).filter(index -> budget.read(mebibyte)).count());
      assertTrue(budget.read(""));
      assertFalse(budget.read("a"));
      assertEquals(2, omissions.count(Omission.BODY));
      assertEquals(0, omissions.count(Omission.FIELD));
   }

   @Test
   void nothingOmittedCountsNothing() {
      new InferenceBudget(new DocumentBudget(omissions)).omit(Omission.STATUS, 0);

      assertEquals(Map.of(), omissions.made());
      omissions.add(Omission.NAME, 2);
      omissions.add(Omission.BODY, 1);
      assertEquals(List.of(Omission.BODY, Omission.NAME), List.copyOf(omissions.made().keySet()));
   }

   @Test
   void aPropertyBeyondTheBudgetIsNotAdded() {
      InferenceBudget budget = new InferenceBudget(new DocumentBudget(omissions));
      IntStream.range(0, InferenceBudget.PLACES - 1).forEach(index -> budget.place());
      SequencedMap<String, BodyValue> members = new LinkedHashMap<>();
      members.put("kept", new BodyScalar(ObservedKind.STRING));
      members.put("dropped", new BodyScalar(ObservedKind.STRING));
      SchemaTally object = new SchemaTally();
      SchemaTally array = new SchemaTally();

      object.add(new BodyObject(new BodyMembers(members)), budget);
      array.add(new BodyArray(List.of(new BodyScalar(ObservedKind.STRING))), budget);

      assertEquals(List.of("type: object", "properties > kept > type: string", "required[0]: kept"),
            FlatDocument.lines(object.schema()));
      assertEquals(List.of("type: array"), FlatDocument.lines(array.schema()));
      assertEquals(2, omissions.count(Omission.FIELD));
   }

   @Test
   void credentialsAreHiddenWithoutCase() {
      HiddenParameters hidden = new HiddenParameters(Set.of("API_KEY", "access_token", "x-amz-signature"));

      assertTrue(hidden.hides(" Api_Key "));
      assertTrue(hidden.hides("ACCESS_TOKEN"));
      assertTrue(hidden.hides("X-Amz-Signature"));
      assertFalse(hidden.hides("X-Amz-Date"));
      assertFalse(hidden.hides("page"));
   }

   @Test
   void aFieldIsRequiredWhenPresentInEveryObject() {
      assertTrue(new Presence(40, 40).required());
      assertFalse(new Presence(37, 40).required());
   }
}
