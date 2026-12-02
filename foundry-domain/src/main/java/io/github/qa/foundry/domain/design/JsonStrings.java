package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.stream.Collectors;

/** Writes a text as a JSON string and reads one back. */
final class JsonStrings {
   private static final Map<Character, Character> ESCAPES = Map.of('n', '\n', 't', '\t', 'r', '\r', 'b', '\b', 'f',
         '\f');
   private static final int UNICODE_DIGITS = 4;

   private JsonStrings() {
   }

   /**
    * The text between quotes, its quotes and backslashes escaped, its controls as
    * {@code \}{@code u00XX}.
    */
   static String quoted(String text) {
      return text.chars().mapToObj(JsonStrings::escaped).collect(Collectors.joining("", "\"", "\""));
   }

   /** The text a JSON string holds, its escapes read. */
   static String unquoted(String quoted) {
      StringBuilder text = new StringBuilder();
      int index = 1;
      while (index < quoted.length() - 1) {
         index = appendCharacter(quoted, index, text);
      }
      return text.toString();
   }

   private static String escaped(int character) {
      if (character == '"' || character == '\\') {
         return "\\" + (char) character;
      }
      if (character < ' ') {
         return String.format("\\u%04x", character);
      }
      return Character.toString(character);
   }

   /** Appends the character, or the escape, at the index; the next index. */
   private static int appendCharacter(String quoted, int index, StringBuilder text) {
      char character = quoted.charAt(index);
      if (character != '\\') {
         text.append(character);
         return index + 1;
      }
      char escaped = quoted.charAt(index + 1);
      if (escaped == 'u') {
         text.append((char) Integer.parseInt(quoted.substring(index + 2, index + 2 + UNICODE_DIGITS), 16));
         return index + 2 + UNICODE_DIGITS;
      }
      text.append(ESCAPES.getOrDefault(escaped, escaped));
      return index + 2;
   }
}
