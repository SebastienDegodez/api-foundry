package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Foundry's own strict reader of an observed JSON body (RFC 8259), for
 * {@code schema.inference v1}: character by character, with no library and no
 * regular expression. Traffic is untrusted (§11 Données): a body longer than
 * {@value #LONGEST} characters, or one that is not valid JSON, is unreadable,
 * every failure caught. A number is told {@code integer} or {@code number} by
 * its characters, never converted, so {@code 1e99999999999} costs nothing.
 * Values nested deeper than {@value #DEEPEST} levels give their kind, their
 * content skipped by counting brackets, without recursion. A member name longer
 * than {@value #LONGEST_NAME} characters is skipped; a repeated name keeps its
 * first value. A string its sender masked is {@link ObservedKind#MASKED}.
 */
final class BodyReader {
   static final int LONGEST = 1_048_576;
   static final int DEEPEST = 16;
   static final int LONGEST_NAME = 128;
   private static final String ESCAPED = "\"\\/bfnrt";
   private static final String UNESCAPED = "\"\\/\b\f\n\r\t";
   private static final int HEXADECIMAL = 16;
   private static final String HEXADECIMAL_DIGITS = "0123456789abcdef";
   private static final int UNICODE_DIGITS = 4;
   private static final char LOWEST_CHARACTER = 0x20;

   private final String text;
   private int position;

   private BodyReader(String text) {
      this.text = text;
   }

   /** The body's value, none when it is too long or not valid JSON. */
   static Optional<BodyValue> read(String text) {
      if (text.length() > LONGEST) {
         return Optional.empty();
      }
      try {
         return Optional.of(new BodyReader(text).whole());
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private BodyValue whole() {
      BodyValue value = value(0);
      skipSpaces();
      require(position == text.length());
      return value;
   }

   private BodyValue value(int depth) {
      skipSpaces();
      char first = text.charAt(position);
      if (depth >= DEEPEST && (first == '{' || first == '[')) {
         return skipped(first);
      }
      return switch (first) {
         case '{' -> object(depth);
         case '[' -> array(depth);
         case '"' -> string();
         case 't' -> literal("true", ObservedKind.BOOLEAN);
         case 'f' -> literal("false", ObservedKind.BOOLEAN);
         case 'n' -> literal("null", ObservedKind.NULL);
         default -> number();
      };
   }

   private BodyValue object(int depth) {
      position++;
      SequencedMap<String, BodyValue> members = new LinkedHashMap<>();
      if (next('}')) {
         return new BodyObject(new BodyMembers(members));
      }
      member(depth, members);
      while (next(',')) {
         member(depth, members);
      }
      require(next('}'));
      return new BodyObject(new BodyMembers(members));
   }

   private void member(int depth, SequencedMap<String, BodyValue> members) {
      skipSpaces();
      require(text.charAt(position) == '"');
      String name = name();
      require(next(':'));
      BodyValue value = value(depth + 1);
      if (name.length() <= LONGEST_NAME) {
         members.putIfAbsent(name, value);
      }
   }

   private BodyValue array(int depth) {
      position++;
      List<BodyValue> elements = new ArrayList<>();
      if (next(']')) {
         return new BodyArray(elements);
      }
      elements.add(value(depth + 1));
      while (next(',')) {
         elements.add(value(depth + 1));
      }
      require(next(']'));
      return new BodyArray(elements);
   }

   /** A string value: masked when {@link MaskedText} says so. */
   private BodyValue string() {
      int start = position;
      name();
      boolean candidate = position - start <= MaskedText.LONGEST + 2;
      if (candidate && MaskedText.masks(new ExampleValue(text.substring(start, position)))) {
         return new BodyScalar(ObservedKind.MASKED);
      }
      return new BodyScalar(ObservedKind.STRING);
   }

   /** The string that starts here, its escapes decoded. */
   private String name() {
      position++;
      StringBuilder name = new StringBuilder();
      char current = text.charAt(position);
      while (current != '"') {
         require(current >= LOWEST_CHARACTER);
         name.append(current == '\\' ? escaped() : current);
         position++;
         current = text.charAt(position);
      }
      position++;
      return name.toString();
   }

   /** The character an escape stands for, the cursor on its last character. */
   private char escaped() {
      position++;
      char escape = text.charAt(position);
      if (escape == 'u') {
         return unicode();
      }
      int known = ESCAPED.indexOf(escape);
      require(known >= 0);
      return UNESCAPED.charAt(known);
   }

   private char unicode() {
      int code = 0;
      for (int digit = 0; digit < UNICODE_DIGITS; digit++) {
         position++;
         int value = HEXADECIMAL_DIGITS.indexOf(Character.toLowerCase(text.charAt(position)));
         require(value >= 0);
         code = code * HEXADECIMAL + value;
      }
      return (char) code;
   }

   private BodyValue literal(String word, ObservedKind kind) {
      require(text.startsWith(word, position));
      position += word.length();
      return new BodyScalar(kind);
   }

   /**
    * A number, read by its characters only:
    * {@code -? (0 | [1-9][0-9]*) (. [0-9]+)? ([eE] [+-]? [0-9]+)?}.
    */
   private BodyValue number() {
      next('-');
      wholePart();
      boolean fraction = at('.');
      if (fraction) {
         position++;
         require(digits() > 0);
      }
      boolean exponent = at('e') || at('E');
      if (exponent) {
         exponentPart();
      }
      return new BodyScalar(fraction || exponent ? ObservedKind.NUMBER : ObservedKind.INTEGER);
   }

   /** {@code 0} alone, or digits that do not start with {@code 0}. */
   private void wholePart() {
      if (at('0')) {
         position++;
         return;
      }
      require(digits() > 0);
   }

   private void exponentPart() {
      position++;
      if (at('+') || at('-')) {
         position++;
      }
      require(digits() > 0);
   }

   /** Skips the ASCII digits here; how many there were. */
   private int digits() {
      int start = position;
      while (position < text.length() && text.charAt(position) >= '0' && text.charAt(position) <= '9') {
         position++;
      }
      return position - start;
   }

   private boolean at(char expected) {
      return position < text.length() && text.charAt(position) == expected;
   }

   /**
    * An object or an array nested too deep: its kind, its content skipped by
    * counting brackets outside strings.
    */
   private BodyValue skipped(char first) {
      int depth = 0;
      do {
         depth += step();
      } while (depth > 0);
      return new BodyScalar(first == '{' ? ObservedKind.OBJECT : ObservedKind.ARRAY);
   }

   /** Moves past one character or one string; how much deeper it goes. */
   private int step() {
      char current = text.charAt(position);
      if (current == '"') {
         name();
         return 0;
      }
      position++;
      return switch (current) {
         case '{', '[' -> 1;
         case '}', ']' -> -1;
         default -> 0;
      };
   }

   /** Skips the expected punctuation, after any space, when it comes next. */
   private boolean next(char expected) {
      skipSpaces();
      boolean found = position < text.length() && text.charAt(position) == expected;
      position += found ? 1 : 0;
      return found;
   }

   private void skipSpaces() {
      while (position < text.length() && " \t\n\r".indexOf(text.charAt(position)) >= 0) {
         position++;
      }
   }

   private static void require(boolean valid) {
      if (!valid) {
         throw new IllegalArgumentException("not valid JSON");
      }
   }
}
