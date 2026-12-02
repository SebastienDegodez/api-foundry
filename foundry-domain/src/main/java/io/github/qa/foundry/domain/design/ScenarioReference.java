package io.github.qa.foundry.domain.design;

import java.text.Normalizer;
import java.util.Locale;
import java.util.Optional;

/**
 * A stable reference to a scenario: its feature's path and its normalized name,
 * written {@code features/pastry.feature#commander-un-millefeuille} (E1.3). The
 * name, not the line, so that the reference survives edits of the file.
 */
public record ScenarioReference(String feature, String name) {
   private static final char SEPARATOR = '#';
   private static final String UNNAMED = "scenario";

   public ScenarioReference {
      if (feature == null || feature.isBlank() || name == null || name.isBlank()) {
         throw new IllegalArgumentException("A scenario reference names a feature and a scenario");
      }
   }

   /**
    * The reference of the scenario of this name in this feature; a scenario whose
    * name holds no letter or digit (Gherkin allows {@code Scenario:} alone) is
    * named {@code scenario}.
    */
   public static ScenarioReference of(String feature, String scenarioName) {
      String normalized = normalized(scenarioName);
      return new ScenarioReference(feature, normalized.isEmpty() ? UNNAMED : normalized);
   }

   /** A reference as a mapping writes it: {@code path#name}. */
   public static ScenarioReference parse(String text) {
      return parsed(text).orElseThrow(
            () -> new IllegalArgumentException("A scenario reference is written feature#scenario: " + text));
   }

   /**
    * A reference as a mapping writes it, {@code path#name}; none when the text
    * names no feature or no scenario.
    */
   public static Optional<ScenarioReference> parsed(String text) {
      int separator = text.lastIndexOf(SEPARATOR);
      if (separator < 0) {
         return Optional.empty();
      }
      String feature = text.substring(0, separator);
      String scenario = normalized(text.substring(separator + 1));
      if (feature.isBlank() || scenario.isEmpty()) {
         return Optional.empty();
      }
      return Optional.of(new ScenarioReference(feature, scenario));
   }

   public String text() {
      return feature + SEPARATOR + name;
   }

   /**
    * Lower case, accents removed, each run of characters other than letters and
    * digits one {@code -}, no {@code -} at either end: « Commander une pâtisserie
    * » is {@code commander-une-patisserie}; letters of other scripts are kept.
    */
   static String normalized(String scenarioName) {
      String unaccented = Normalizer.normalize(scenarioName, Normalizer.Form.NFD).replaceAll("\\p{M}", "");
      return unaccented.toLowerCase(Locale.ROOT).replaceAll("[^\\p{L}\\p{N}]+", "-").replaceAll("^-|-$", "");
   }
}
