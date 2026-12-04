package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.regex.Pattern;

/**
 * The business header that correlates the calls of a journey (§14 H9), its name
 * lower-cased as the traffic keeps header names: 1 to 64 letters, digits,
 * {@code -}, {@code _} or {@code .} ({@link CorrelationHeaderInvalid}).
 */
public record CorrelationHeader(String name) {
   /** The header a team correlates by when it names none. */
   public static final String STANDARD = "x-correlation-id";
   private static final Pattern NAME = Pattern.compile("[a-z0-9._\\-]{1,64}");

   public CorrelationHeader {
      if (name == null || !NAME.matcher(name).matches()) {
         throw new CorrelationHeaderInvalid();
      }
   }

   /** The header as written, lower-cased; {@value #STANDARD} when blank. */
   public static CorrelationHeader of(String written) {
      String name = written == null ? "" : written.strip().toLowerCase(Locale.ROOT);
      return new CorrelationHeader(name.isEmpty() ? STANDARD : name);
   }
}
