package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.Random;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;
import java.util.stream.IntStream;

/**
 * A text that matches a declared pattern ({@code ORD-104233} for
 * {@code ^ORD-[0-9]{6}$}, PRD §9). Reads the common part of the regular
 * expressions: literals, {@code .}, classes with ranges and negation,
 * {@code \d \w \s}, groups, alternatives, the quantifiers {@code ? * + {n}
 * {n,} {n,m}} and the anchors. Anything else (look-around, back-reference,
 * {@code \b}, {@code \p}) gives no value, as does a text the pattern would not
 * find.
 */
final class PatternValues {
   private static final String DIGITS = "0123456789";
   private static final String WORD = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_";
   private static final String ALPHANUMERIC = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
   private static final int UNBOUNDED_EXTRA = 3;

   private final String pattern;
   private final Random random;
   private int position;

   private PatternValues(String pattern, Random random) {
      this.pattern = pattern;
      this.random = random;
   }

   static Optional<String> matching(String pattern, Random random) {
      try {
         StringBuilder text = new StringBuilder();
         new PatternValues(pattern, random).alternatives().write(text);
         return Optional.of(text.toString()).filter(value -> Pattern.compile(pattern).matcher(value).find());
      } catch (UnsupportedPattern | PatternSyntaxException | NumberFormatException
            | IndexOutOfBoundsException unsupported) {
         return Optional.empty();
      }
   }

   private Node alternatives() {
      List<Node> branches = new ArrayList<>();
      branches.add(sequence());
      while (at('|')) {
         position++;
         branches.add(sequence());
      }
      return text -> branches.get(random.nextInt(branches.size())).write(text);
   }

   private Node sequence() {
      List<Node> nodes = new ArrayList<>();
      while (position < pattern.length() && !at('|') && !at(')')) {
         nodes.add(quantified(atom()));
      }
      return text -> nodes.forEach(node -> node.write(text));
   }

   private Node atom() {
      char character = pattern.charAt(position++);
      return switch (character) {
         case '(' -> group();
         case '[' -> characterClass();
         case '.' -> oneOf(ALPHANUMERIC);
         case '\\' -> escaped();
         case '^', '$' -> text -> {
         };
         case '*', '+', '?', '{', ')' -> throw new UnsupportedPattern();
         default -> text -> text.append(character);
      };
   }

   private Node group() {
      if (at('?')) {
         if (pattern.startsWith("?:", position)) {
            position += 2;
         } else {
            throw new UnsupportedPattern();
         }
      }
      Node inside = alternatives();
      expect(')');
      return inside;
   }

   private Node characterClass() {
      boolean negated = at('^');
      if (negated) {
         position++;
      }
      StringBuilder members = new StringBuilder();
      while (!at(']')) {
         char first = classCharacter(members);
         if (at('-') && position + 1 < pattern.length() && pattern.charAt(position + 1) != ']') {
            position++;
            char last = classCharacter(members);
            IntStream.rangeClosed(first, last).forEach(member -> members.append((char) member));
         }
      }
      position++;
      String choices = negated ? printableExcept(members.toString()) : members.toString();
      return oneOf(choices);
   }

   /**
    * One character of a class, appended to it; an escape class appends all its
    * characters.
    */
   private char classCharacter(StringBuilder members) {
      if (position >= pattern.length()) {
         throw new UnsupportedPattern();
      }
      char character = pattern.charAt(position++);
      if (character != '\\') {
         members.append(character);
         return character;
      }
      char escaped = pattern.charAt(position++);
      String predefined = predefined(escaped);
      if (predefined != null) {
         members.append(predefined);
         return predefined.charAt(predefined.length() - 1);
      }
      char literal = literal(escaped);
      members.append(literal);
      return literal;
   }

   private Node escaped() {
      char escaped = pattern.charAt(position++);
      String predefined = predefined(escaped);
      if (predefined != null) {
         return oneOf(predefined);
      }
      char literal = literal(escaped);
      return text -> text.append(literal);
   }

   private static String predefined(char escaped) {
      return switch (escaped) {
         case 'd' -> DIGITS;
         case 'w' -> WORD;
         case 's' -> " ";
         default -> null;
      };
   }

   private static char literal(char escaped) {
      if (Character.isLetterOrDigit(escaped)) {
         return switch (escaped) {
            case 't' -> '\t';
            case 'n' -> '\n';
            default -> throw new UnsupportedPattern();
         };
      }
      return escaped;
   }

   private Node quantified(Node atom) {
      if (position >= pattern.length()) {
         return atom;
      }
      int[] bounds = switch (pattern.charAt(position)) {
         case '?' -> new int[]{0, 1};
         case '*' -> new int[]{0, UNBOUNDED_EXTRA};
         case '+' -> new int[]{1, 1 + UNBOUNDED_EXTRA};
         case '{' -> braces();
         default -> null;
      };
      if (bounds == null) {
         return atom;
      }
      position++;
      if (at('?') || at('+')) {
         position++;
      }
      int minimum = bounds[0];
      int choices = bounds[1] - minimum + 1;
      if (choices < 1) {
         throw new UnsupportedPattern();
      }
      return text -> IntStream.range(0, minimum + random.nextInt(choices)).forEach(repeat -> atom.write(text));
   }

   /**
    * {@code {n}}, {@code {n,}} or {@code {n,m}}, the position left on its closing
    * brace.
    */
   private int[] braces() {
      int close = pattern.indexOf('}', position);
      if (close < 0) {
         throw new UnsupportedPattern();
      }
      String[] counts = pattern.substring(position + 1, close).split(",", -1);
      position = close;
      int minimum = Integer.parseInt(counts[0].strip());
      if (counts.length == 1) {
         return new int[]{minimum, minimum};
      }
      return new int[]{minimum, counts[1].isBlank() ? minimum + UNBOUNDED_EXTRA : Integer.parseInt(counts[1].strip())};
   }

   private Node oneOf(String choices) {
      if (choices.isEmpty()) {
         throw new UnsupportedPattern();
      }
      return text -> text.append(choices.charAt(random.nextInt(choices.length())));
   }

   private static String printableExcept(String excluded) {
      StringBuilder printable = new StringBuilder();
      ALPHANUMERIC.chars().filter(character -> excluded.indexOf(character) < 0)
            .forEach(character -> printable.append((char) character));
      return printable.toString();
   }

   private boolean at(char expected) {
      return position < pattern.length() && pattern.charAt(position) == expected;
   }

   private void expect(char expected) {
      if (!at(expected)) {
         throw new UnsupportedPattern();
      }
      position++;
   }

   /** A text being written. */
   private interface Node {
      void write(StringBuilder text);
   }

   /** A part of a regular expression this generator does not read. */
   private static final class UnsupportedPattern extends RuntimeException {
      UnsupportedPattern() {
         super(null, null, false, false);
      }
   }
}
