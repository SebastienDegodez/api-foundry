package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

class SetupAuthorTest {
   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = " ")
   void aFirstLaunchIsRunByANamedPerson(String name) {
      assertThrows(IllegalArgumentException.class, () -> new SetupAuthor(name));
   }

   @Test
   void theAuthorKeepsTheName() {
      assertEquals("nadia", new SetupAuthor("nadia").name());
   }
}
