package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * What a contract declares about a field's values: its numeric range, and the
 * constraints on its text, length range and pattern, kept as written. The
 * catalogue algorithms read them (E1.12); the declared errors violate the
 * pattern (E1.17); the generators respect them (§9, story #16).
 */
public record SchemaConstraints(NumericRange range, TextConstraints text) {
   public SchemaConstraints(NumericRange range, LengthRange length, Optional<String> pattern) {
      this(range, new TextConstraints(length, pattern));
   }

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

   public LengthRange length() {
      return text.length();
   }

   public Optional<String> pattern() {
      return text.pattern();
   }

   /** The pattern compiled; none when absent or unreadable. */
   Optional<Pattern> compiledPattern() {
      return text.compiledPattern();
   }

   /**
    * The violation of its pattern, when a candidate escapes it; none without a
    * readable pattern (E1.17).
    */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return text.violations(field);
   }
}
