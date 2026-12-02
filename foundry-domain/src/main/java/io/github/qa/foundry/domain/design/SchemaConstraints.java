package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;
import java.util.stream.Stream;

/**
 * What a contract declares about a field's values beyond its type: its numeric
 * range and its pattern, kept as written.
 */
public record SchemaConstraints(NumericRange range, Optional<String> pattern) {
   /** The texts tried, in order, to violate a pattern. */
   private static final String[] PATTERN_CANDIDATES = {"!", "0", "a", ""};

   public static SchemaConstraints none() {
      return new SchemaConstraints(NumericRange.none(), Optional.empty());
   }

   /** A schema that declares only a pattern. */
   public static SchemaConstraints pattern(String pattern) {
      return new SchemaConstraints(NumericRange.none(), Optional.of(pattern));
   }

   /**
    * One violation of its pattern when a candidate escapes it; none for an
    * unreadable pattern (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return pattern.flatMap(SchemaConstraints::patternEscape).stream()
            .map(value -> ConstraintViolation.replacing(field, Constraint.PATTERN, value));
   }

   private static Optional<ExampleValue> patternEscape(String pattern) {
      try {
         Pattern declared = Pattern.compile(pattern);
         return Stream.of(PATTERN_CANDIDATES).filter(candidate -> !declared.matcher(candidate).find()).findFirst()
               .map(candidate -> new ExampleValue(JsonMembers.quoted(candidate)));
      } catch (PatternSyntaxException unreadable) {
         return Optional.empty();
      }
   }
}
