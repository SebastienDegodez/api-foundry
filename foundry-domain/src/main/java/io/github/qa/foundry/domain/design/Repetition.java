package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.Random;

/**
 * How many times a part of a pattern repeats: {@code ?}, {@code *}, {@code +},
 * {@code {n}}, {@code {n,}} or {@code {n,m}}, a lazy or possessive mark
 * ignored. An unbounded repetition writes at most three more; a repetition
 * writes at most {@value #LONGEST} times, and one that must write more is not
 * read.
 */
record Repetition(int minimum, int maximum) {
   static final int LONGEST = 1000;
   private static final int UNBOUNDED_EXTRA = 3;

   Repetition {
      if (maximum < minimum || minimum > LONGEST) {
         throw new UnsupportedPattern();
      }
      maximum = Math.min(maximum, LONGEST);
   }

   /** The repetition that comes next, read; none when no quantifier does. */
   static Optional<Repetition> read(PatternCursor cursor) {
      Optional<Repetition> repetition = quantifier(cursor);
      repetition.ifPresent(read -> skipMark(cursor));
      return repetition;
   }

   /** The number of times to write, drawn from the random. */
   int count(Random random) {
      return minimum + random.nextInt(maximum - minimum + 1);
   }

   private static Optional<Repetition> quantifier(PatternCursor cursor) {
      if (cursor.skip('?')) {
         return Optional.of(new Repetition(0, 1));
      }
      if (cursor.skip('*')) {
         return Optional.of(new Repetition(0, UNBOUNDED_EXTRA));
      }
      if (cursor.skip('+')) {
         return Optional.of(new Repetition(1, 1 + UNBOUNDED_EXTRA));
      }
      if (cursor.skip('{')) {
         return Optional.of(braces(cursor.upTo('}')));
      }
      return Optional.empty();
   }

   /** {@code n}, {@code n,} or {@code n,m}, as written between braces. */
   private static Repetition braces(String counts) {
      String[] bounds = counts.split(",", -1);
      int minimum = Integer.parseInt(bounds[0].strip());
      if (bounds.length == 1) {
         return new Repetition(minimum, minimum);
      }
      String maximum = bounds[1].strip();
      return new Repetition(minimum, maximum.isEmpty() ? minimum + UNBOUNDED_EXTRA : Integer.parseInt(maximum));
   }

   private static void skipMark(PatternCursor cursor) {
      if (!cursor.skip('?')) {
         cursor.skip('+');
      }
   }
}
