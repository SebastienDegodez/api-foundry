package io.github.qa.foundry.domain.shared;

import java.util.ArrayList;
import java.util.List;

/**
 * Reads the tokens of a glob without braces, left to right: {@code **},
 * {@code *}, {@code ?}, a character class {@code [...]}, a character escaped by
 * a backslash, any other character as itself. A class or an escape left open is
 * refused.
 */
final class GlobReader {
   private final String text;
   private int position;

   GlobReader(String text) {
      this.text = text;
   }

   List<GlobToken> tokens() {
      List<GlobToken> tokens = new ArrayList<>();
      while (position < text.length()) {
         tokens.add(next());
      }
      return tokens;
   }

   private GlobToken next() {
      char character = text.charAt(position++);
      if (character == '*') {
         return star();
      }
      if (character == '?') {
         return GlobWildcard.ONE_CHARACTER;
      }
      if (character == '[') {
         return characterClass();
      }
      if (character == '\\') {
         return escaped();
      }
      return new GlobLiteral(character);
   }

   private GlobToken star() {
      boolean across = position < text.length() && text.charAt(position) == '*';
      position += across ? 1 : 0;
      return across ? GlobWildcard.ACROSS_FOLDERS : GlobWildcard.IN_FOLDER;
   }

   private GlobToken characterClass() {
      int close = text.indexOf(']', position);
      if (close == -1) {
         throw new IllegalArgumentException("a character class is closed by ]");
      }
      String body = text.substring(position, close);
      position = close + 1;
      return GlobCharacterClass.of(body);
   }

   private GlobToken escaped() {
      if (position >= text.length()) {
         throw new IllegalArgumentException("a backslash escapes a character");
      }
      return new GlobLiteral(text.charAt(position++));
   }
}
