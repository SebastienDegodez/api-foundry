package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * One segment of an observed path, between two {@code /} (E2.8): variable when
 * it holds a digit and is not a version ({@code C-1042}, {@code 7f3a},
 * {@code 42}, never {@code v1} nor {@code v2.1}); a word when it holds none
 * ({@code orders}, {@code order-lines}).
 */
public record PathSegment(String text) {
   private static final Pattern DIGIT = Pattern.compile("\\p{Nd}");
   private static final Pattern VERSION = Pattern.compile("[vV]\\p{Nd}+(\\.\\p{Nd}+)*");

   boolean variable() {
      return DIGIT.matcher(text).find() && !VERSION.matcher(text).matches();
   }

   boolean word() {
      return !text.isEmpty() && !DIGIT.matcher(text).find();
   }

   /** Its text percent-decoded, leniently. */
   String decoded() {
      return PercentDecoding.segment(text);
   }
}
