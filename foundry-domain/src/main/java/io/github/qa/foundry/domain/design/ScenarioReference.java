package io.github.qa.foundry.domain.design;

import java.text.Normalizer;
import java.util.Locale;

/**
 * A stable reference to a scenario: its feature's path and its normalized name,
 * written {@code features/pastry.feature#commander-un-millefeuille} (E1.3). The
 * name, not the line, so that the reference survives edits of the file.
 */
public record ScenarioReference(String feature, String name) {
   private static final char SEPARATOR = '#';

   public ScenarioReference {
      if (feature == null || feature.isBlank() || name == null || name.isBlank()) {
         throw new IllegalArgumentException("A scenario reference names a feature and a scenario");
      }
   }

   /** The reference of the scenario of this name in this feature. */
   public static ScenarioReference of(String feature, String scenarioName) {
      return new ScenarioReference(feature, normalized(scenarioName));
   }

   /** A reference as a mapping writes it: {@code path#name}. */
   public static ScenarioReference parse(String text) {
      if (text.indexOf(SEPARATOR) == -1) {
         throw new IllegalArgumentException("A scenario reference is written feature#scenario: " + text);
      }
      int separator = text.lastIndexOf(SEPARATOR);
      return new ScenarioReference(text.substring(0, separator), normalized(text.substring(separator + 1)));
   }

   public String text() {
      return feature + SEPARATOR + name;
   }

   /**
    * Lower case, accents removed, each run of other characters one {@code -}, no
    * {@code -} at either end: « Commander une pâtisserie » is
    * {@code commander-une-patisserie}.
    */
   static String normalized(String scenarioName) {
      String unaccented = Normalizer.normalize(scenarioName, Normalizer.Form.NFD).replaceAll("\\p{M}", "");
      return unaccented.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]+", "-").replaceAll("^-|-$", "");
   }
}
