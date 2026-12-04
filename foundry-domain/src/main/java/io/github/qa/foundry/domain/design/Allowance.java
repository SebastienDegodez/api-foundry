package io.github.qa.foundry.domain.design;

/**
 * What one operation may still spend: places, each a field of the document, and
 * characters of body text read.
 */
final class Allowance {
   private int places;
   private long characters;

   Allowance(int places, long characters) {
      this.places = places;
      this.characters = characters;
   }

   boolean place() {
      boolean left = places > 0;
      places -= left ? 1 : 0;
      return left;
   }

   boolean read(String body) {
      boolean left = body.length() <= characters;
      characters -= left ? body.length() : 0;
      return left;
   }
}
