package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * What one consolidation may spend (§11 Données, cost): places, characters;
 * what goes beyond is not added, never refused. And the parameters a
 * consolidated document never names.
 */
class InferenceBudgetTest {
   @Test
   void atMostTwoThousandPlaces() {
      InferenceBudget budget = new InferenceBudget();

      assertEquals(InferenceBudget.PLACES,
            IntStream.range(0, InferenceBudget.PLACES + 5).filter(index -> budget.place()).count());
      assertFalse(budget.place());
   }

   @Test
   void atMostSixteenMebibytesOfBodyText() {
      InferenceBudget budget = new InferenceBudget();
      String mebibyte = "a".repeat(1_048_576);

      assertEquals(16, IntStream.range(0, 17).filter(index -> budget.read(mebibyte)).count());
      assertTrue(budget.read(""));
      assertFalse(budget.read("a"));
   }

   @Test
   void aPropertyBeyondTheBudgetIsNotAdded() {
      InferenceBudget budget = new InferenceBudget();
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
   }

   @Test
   void credentialsAndAmazonParametersAreHiddenWithoutCase() {
      HiddenParameters hidden = new HiddenParameters(Set.of("API_KEY", "access_token"));

      assertTrue(hidden.hides(" Api_Key "));
      assertTrue(hidden.hides("ACCESS_TOKEN"));
      assertTrue(hidden.hides("X-Amz-Date"));
      assertFalse(hidden.hides("page"));
      assertFalse(hidden.hides("key"));
   }

   @Test
   void aFieldIsRequiredWhenPresentInEveryObject() {
      assertTrue(new Presence(40, 40).required());
      assertFalse(new Presence(37, 40).required());
   }
}
