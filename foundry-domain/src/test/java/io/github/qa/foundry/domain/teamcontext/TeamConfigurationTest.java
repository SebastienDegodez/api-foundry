package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The PR language and the dictionary names of a team folder: branches no
 * acceptance criterion of story #32 reaches (teamcontext.md § Value objects).
 */
class TeamConfigurationTest {

   @Test
   void aGenerationDrawsFromTheConfiguredSeed() {
      assertEquals(new Seed("4211"),
            new TeamConfiguration(Optional.of(new Seed("4211")), PrLanguage.configured("fr")).generationSeed());
   }

   @ParameterizedTest
   @ValueSource(strings = {"fr", "en"})
   void thePrLanguageIsFrenchOrEnglish(String code) {
      assertEquals(code, PrLanguage.configured(code).code());
   }

   @Test
   void thePrLanguageIsEnglishWhenTheConfigurationNamesNone() {
      assertEquals(new PrLanguage("en"), PrLanguage.configured(null));
   }

   @ParameterizedTest
   @ValueSource(strings = {"de", "FR", ""})
   void anyOtherPrLanguageIsRefused(String code) {
      PrLanguageNotSupported refusal = assertThrows(PrLanguageNotSupported.class, () -> PrLanguage.configured(code));
      assertEquals(code, refusal.language());
   }

   @ParameterizedTest
   @NullSource
   @ValueSource(strings = {"", " "})
   void aDictionaryHasAName(String name) {
      assertThrows(IllegalArgumentException.class, () -> new DictionaryName(name));
   }

   @Test
   void aDictionaryKeepsItsFileName() {
      assertEquals("iban-fr.csv", new DictionaryName("iban-fr.csv").value());
   }
}
