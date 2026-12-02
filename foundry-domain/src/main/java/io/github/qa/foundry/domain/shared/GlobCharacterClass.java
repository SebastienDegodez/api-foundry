package io.github.qa.foundry.domain.shared;

import java.util.ArrayList;
import java.util.List;

/**
 * A character class of a glob, {@code [abc]}, {@code [a-z]} or, negated,
 * {@code [!0-9]}: one character of a folder name, among its ranges or, negated,
 * outside them.
 */
record GlobCharacterClass(List<GlobCharacterRange> ranges, boolean negated) implements GlobToken {
   private static final char NEGATION = '!';
   private static final char RANGE = '-';
   private static final char SEPARATOR = '/';

   GlobCharacterClass {
      ranges = List.copyOf(ranges);
      if (ranges.isEmpty()) {
         throw new IllegalArgumentException("a character class names at least one character");
      }
   }

   /** The class written between {@code [} and {@code ]}. */
   static GlobCharacterClass of(String body) {
      boolean negated = !body.isEmpty() && body.charAt(0) == NEGATION;
      return new GlobCharacterClass(ranges(negated ? body.substring(1) : body), negated);
   }

   @Override
   public boolean accepts(char character) {
      return character != SEPARATOR && ranges.stream().anyMatch(range -> range.holds(character)) != negated;
   }

   @Override
   public boolean repeats() {
      return false;
   }

   private static List<GlobCharacterRange> ranges(String members) {
      List<GlobCharacterRange> ranges = new ArrayList<>();
      int index = 0;
      while (index < members.length()) {
         index = addRange(members, index, ranges);
      }
      return ranges;
   }

   private static int addRange(String members, int index, List<GlobCharacterRange> ranges) {
      boolean range = index + 2 < members.length() && members.charAt(index + 1) == RANGE;
      ranges.add(new GlobCharacterRange(members.charAt(index), members.charAt(range ? index + 2 : index)));
      return index + (range ? 3 : 1);
   }
}
