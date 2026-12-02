package io.github.qa.foundry.domain.shared;

/**
 * The characters from {@code first} to {@code last}, both included, of a
 * character class ({@code a-z}).
 */
record GlobCharacterRange(char first, char last) {
   GlobCharacterRange {
      if (first > last) {
         throw new IllegalArgumentException("a range of a character class goes up: " + first + "-" + last);
      }
   }

   boolean holds(char character) {
      return first <= character && character <= last;
   }
}
