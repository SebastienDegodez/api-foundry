package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Random;
import java.util.stream.IntStream;

/**
 * Reads a pattern into the parts that write a text it matches: alternatives,
 * sequences, groups (capturing or {@code (?:)}), classes, escapes, {@code .},
 * literals, repetitions and anchors. Each choice is drawn from the random.
 */
final class PatternParser {
   private static final int LONGEST_TEXT = 10 * Repetition.LONGEST;

   private final PatternCursor cursor;
   private final Random random;

   PatternParser(PatternCursor cursor, Random random) {
      this.cursor = cursor;
      this.random = random;
   }

   /** The whole pattern; refused when it does not end where it should. */
   PatternNode parse() {
      PatternNode pattern = alternatives();
      if (!cursor.atEnd()) {
         throw new UnsupportedPattern();
      }
      return pattern;
   }

   private PatternNode alternatives() {
      List<PatternNode> branches = new ArrayList<>();
      branches.add(sequence());
      while (cursor.skip('|')) {
         branches.add(sequence());
      }
      return text -> branches.get(random.nextInt(branches.size())).write(text);
   }

   private PatternNode sequence() {
      List<PatternNode> parts = new ArrayList<>();
      while (!cursor.atEnd() && !cursor.at('|') && !cursor.at(')')) {
         parts.add(repeated(atom()));
      }
      return text -> parts.forEach(part -> part.write(text));
   }

   private PatternNode atom() {
      char character = cursor.next();
      return switch (character) {
         case '(' -> group();
         case '[' -> oneOf(CharacterClass.read(cursor));
         case '.' -> oneOf(PatternEscapes.ALPHANUMERIC);
         case '\\' -> escaped();
         case '^', '$' -> text -> {
         };
         case '*', '+', '?', '{', ')' -> throw new UnsupportedPattern();
         default -> text -> text.append(character);
      };
   }

   /**
    * A group whose opening parenthesis was just read; only {@code (?:)} of the
    * {@code (?} groups.
    */
   private PatternNode group() {
      if (cursor.at('?') && !cursor.skip("?:")) {
         throw new UnsupportedPattern();
      }
      PatternNode inside = alternatives();
      cursor.expect(')');
      return inside;
   }

   private PatternNode escaped() {
      char escaped = cursor.next();
      return PatternEscapes.predefined(escaped).map(this::oneOf).orElseGet(() -> {
         char literal = PatternEscapes.literal(escaped);
         return text -> text.append(literal);
      });
   }

   private PatternNode repeated(PatternNode atom) {
      return Repetition.read(cursor).<PatternNode>map(repetition -> text -> IntStream.range(0, repetition.count(random))
            .forEach(time -> withinLongest(atom, text))).orElse(atom);
   }

   /**
    * Writes the part, refused once the text is longer than an example needs
    * ({@value #LONGEST_TEXT} characters): nested repetitions multiply.
    */
   private static void withinLongest(PatternNode atom, StringBuilder text) {
      if (text.length() > LONGEST_TEXT) {
         throw new UnsupportedPattern();
      }
      atom.write(text);
   }

   private PatternNode oneOf(String choices) {
      if (choices.isEmpty()) {
         throw new UnsupportedPattern();
      }
      return text -> text.append(choices.charAt(random.nextInt(choices.length())));
   }
}
