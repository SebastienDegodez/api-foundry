package io.github.qa.foundry.domain.design;

/**
 * What one consolidation may still spend (§11 Données, cost): at most
 * {@value #PLACES} places, each a field of the document, and
 * {@value #CHARACTERS} characters of body text read. What goes beyond is not
 * added, never refused.
 */
final class InferenceBudget {
   static final int PLACES = 2_000;
   static final long CHARACTERS = 16L * 1_048_576;

   private int places;
   private long characters;

   InferenceBudget() {
      this.places = PLACES;
      this.characters = CHARACTERS;
   }

   /** Takes one place, when one is left. */
   boolean place() {
      boolean left = places > 0;
      places -= left ? 1 : 0;
      return left;
   }

   /** Takes the characters of a body, when that many are left. */
   boolean read(String body) {
      boolean left = body.length() <= characters;
      characters -= left ? body.length() : 0;
      return left;
   }
}
