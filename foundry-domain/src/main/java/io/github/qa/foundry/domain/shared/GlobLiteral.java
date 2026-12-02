package io.github.qa.foundry.domain.shared;

/** A character a glob names as itself. */
record GlobLiteral(char character) implements GlobToken {
   @Override
   public boolean accepts(char candidate) {
      return candidate == character;
   }

   @Override
   public boolean repeats() {
      return false;
   }
}
