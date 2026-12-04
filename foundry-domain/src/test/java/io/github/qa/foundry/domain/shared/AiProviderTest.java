package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/** The name of an AI provider a team space chooses (E4.5). */
class AiProviderTest {
   @ParameterizedTest
   @ValueSource(strings = {"copilot-cli", "openai", "a", "0local"})
   void namesAProviderOfLowerCaseLettersDigitsAndDashes(String name) {
      assertEquals(Optional.of(new AiProvider(name)), AiProvider.named(name));
   }

   @Test
   void namesAProviderOfFortyCharactersAtMost() {
      assertEquals(Optional.of(new AiProvider("a".repeat(40))), AiProvider.named("a".repeat(40)));
      assertEquals(Optional.empty(), AiProvider.named("a".repeat(41)));
   }

   @ParameterizedTest
   @ValueSource(strings = {"none", "", "Copilot", "-cli", "copilot cli", "copilot;rm", "../openai"})
   void namesNoProviderForNoneOrAnyOtherText(String text) {
      assertEquals(Optional.empty(), AiProvider.named(text));
   }

   @Test
   void namesNoProviderWithoutText() {
      assertEquals(Optional.empty(), AiProvider.named(null));
   }

   @Test
   void refusesAnotherName() {
      assertThrows(IllegalArgumentException.class, () -> new AiProvider("Copilot CLI"));
      assertThrows(IllegalArgumentException.class, () -> new AiProvider(null));
   }
}
