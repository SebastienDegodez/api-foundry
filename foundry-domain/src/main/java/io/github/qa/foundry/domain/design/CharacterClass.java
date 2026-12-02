package io.github.qa.foundry.domain.design;

import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The characters a class of a pattern allows ({@code [A-Z0-9_]},
 * {@code [^0-9]}): its members, ranges and escaped classes; a negated class
 * allows the letters and digits it does not name.
 */
final class CharacterClass {
   private final PatternCursor cursor;
   private final StringBuilder members = new StringBuilder();

   private CharacterClass(PatternCursor cursor) {
      this.cursor = cursor;
   }

   /** The characters of the class whose opening bracket was just read. */
   static String read(PatternCursor cursor) {
      return new CharacterClass(cursor).choices();
   }

   private String choices() {
      boolean negated = cursor.skip('^');
      while (!cursor.skip(']')) {
         member();
      }
      return negated ? alphanumericExcept(members.toString()) : members.toString();
   }

   /** One member, or a range from it to the next one. */
   private void member() {
      char first = character();
      if (cursor.atRangeDash()) {
         cursor.next();
         char last = character();
         IntStream.rangeClosed(first, last).forEach(member -> members.append((char) member));
      }
   }

   /**
    * One character, appended; an escaped class appends all its characters and
    * gives its last.
    */
   private char character() {
      char character = cursor.next();
      if (character != '\\') {
         members.append(character);
         return character;
      }
      char escaped = cursor.next();
      String appended = PatternEscapes.predefined(escaped)
            .orElseGet(() -> Character.toString(PatternEscapes.literal(escaped)));
      members.append(appended);
      return appended.charAt(appended.length() - 1);
   }

   private static String alphanumericExcept(String excluded) {
      return PatternEscapes.ALPHANUMERIC.chars().filter(character -> excluded.indexOf(character) < 0)
            .mapToObj(Character::toString).collect(Collectors.joining());
   }
}
