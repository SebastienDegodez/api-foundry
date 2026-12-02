package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;
import java.util.stream.Stream;

/**
 * What a contract declares about a text value: its length range and its
 * pattern, kept as written (E1.12, E1.17).
 */
public record TextConstraints(LengthRange length, Optional<String> pattern) {
   /** The texts tried, in order, to violate a pattern (E1.17). */
   private static final String[] PATTERN_CANDIDATES = {"!", "0", "a", ""};

   /** The pattern compiled; none when absent or unreadable. */
   Optional<Pattern> compiledPattern() {
      return pattern.flatMap(TextConstraints::compiled);
   }

   /**
    * The violation of its pattern, when a candidate escapes it; none without a
    * readable pattern (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return compiledPattern()
            .flatMap(declared -> Stream.of(PATTERN_CANDIDATES).filter(candidate -> !declared.matcher(candidate).find())
                  .findFirst())
            .map(candidate -> ConstraintViolation.replacing(field, Constraint.PATTERN, ExampleValue.ofText(candidate)))
            .stream();
   }

   private static Optional<Pattern> compiled(String pattern) {
      try {
         return Optional.of(Pattern.compile(pattern));
      } catch (PatternSyntaxException unreadable) {
         return Optional.empty();
      }
   }
}
