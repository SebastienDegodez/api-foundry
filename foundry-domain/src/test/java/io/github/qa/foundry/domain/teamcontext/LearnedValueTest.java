package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * What a correction teaches the memory of a team space (E4.2, §11 Données): the
 * field and the value, or nothing.
 */
class LearnedValueTest {
   private static final LearnedValue CUSTOMER = new LearnedValue(new MemoryField("customer.id"),
         new MemoryValue("CUS-20931"));

   @Test
   void aCorrectionTeachesItsFieldAndItsValue() {
      assertEquals(Optional.of(CUSTOMER), LearnedValue.corrected("response.body[0].customer.id", "\"CUS-20931\""));
   }

   @Test
   void aCorrectionOfACredentialOrOutOfAPlaceOrOfAnObjectTeachesNothing() {
      assertEquals(Optional.empty(), LearnedValue.corrected("request.body.user.password", "\"Secret123\""));
      assertEquals(Optional.empty(), LearnedValue.corrected("request.headers.id", "\"CUS-20931\""));
      assertEquals(Optional.empty(), LearnedValue.corrected("request.body.customer", "{\"id\":\"CUS-20931\"}"));
   }

   @Test
   void aValueIsNamedByItsFieldAndItsTextWithinBounds() {
      assertEquals(Optional.of(CUSTOMER), LearnedValue.named("customer.id", "CUS-20931"));
      assertEquals(Optional.empty(), LearnedValue.named("customer id", "CUS-20931"));
      assertEquals(Optional.empty(), LearnedValue.named("customer.id", null));
      assertEquals(Optional.empty(), LearnedValue.named(null, "CUS-20931"));
   }
}
