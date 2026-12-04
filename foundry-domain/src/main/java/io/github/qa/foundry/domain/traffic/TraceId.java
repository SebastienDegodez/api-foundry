package io.github.qa.foundry.domain.traffic;

import java.util.Locale;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * The trace id of the span an exchange was read from (E2.9): 32 lower-case
 * hexadecimal characters, not all zero, OpenTelemetry's invalid trace id. It
 * points a person to the trace that proves a divergence. Untrusted text (§11
 * Données): any other value reads as absent, never cut nor completed.
 */
public record TraceId(String value) {
   private static final Pattern HEXADECIMAL = Pattern.compile("[0-9a-f]{32}");
   private static final String INVALID = "0".repeat(32);

   public TraceId {
      if (!HEXADECIMAL.matcher(value).matches() || INVALID.equals(value)) {
         throw new IllegalArgumentException("A trace id is 32 lower-case hexadecimal characters, not all zero");
      }
   }

   /**
    * The trace id of that text, any case, none when it is not one: at most 32
    * characters are ever looked at.
    */
   public static Optional<TraceId> read(String text) {
      return Optional.of(text.strip()).filter(candidate -> candidate.length() == INVALID.length())
            .map(candidate -> candidate.toLowerCase(Locale.ROOT))
            .filter(candidate -> HEXADECIMAL.matcher(candidate).matches() && !INVALID.equals(candidate))
            .map(TraceId::new);
   }
}
