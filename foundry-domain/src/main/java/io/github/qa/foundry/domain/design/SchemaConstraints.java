package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;
import java.util.stream.Stream;

/**
 * What a contract declares about a field's values: its numeric range, its
 * length range and its pattern, kept as written. The catalogue algorithms read
 * them (E1.12); the declared errors violate the pattern (E1.17); the generators
 * respect them (§9, story #16).
 */
public record SchemaConstraints(NumericRange range, LengthRange length, Optional<String> pattern) {
   /** The texts tried, in order, to violate a pattern (E1.17). */
   private static final String[] PATTERN_CANDIDATES = {"!", "0", "a", ""};

   /** Constraints without length range. */
   public SchemaConstraints(NumericRange range, Optional<String> pattern) {
      this(range, LengthRange.none(), pattern);
   }

   public static SchemaConstraints none() {
      return new SchemaConstraints(NumericRange.none(), LengthRange.none(), Optional.empty());
   }

   /** Only a pattern, kept as written. */
   public static SchemaConstraints pattern(String pattern) {
      return new SchemaConstraints(NumericRange.none(), LengthRange.none(), Optional.ofNullable(pattern));
   }

   /** The pattern compiled; none when absent or unreadable. */
   Optional<Pattern> compiledPattern() {
      return pattern.flatMap(SchemaConstraints::compiled);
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
