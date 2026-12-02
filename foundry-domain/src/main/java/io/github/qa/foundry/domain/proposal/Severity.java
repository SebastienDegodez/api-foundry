package io.github.qa.foundry.domain.proposal;

import java.util.Arrays;
import java.util.Locale;

/**
 * How a change affects the consumers of the API (E1.20): from the submission,
 * {@code compatible} when it names none, until the compatibility classification
 * of E1.14 exists.
 */
public enum Severity {
   BREAKING, COMPATIBLE;

   /** The severity written {@code breaking} or {@code compatible}. */
   public static Severity named(String text) {
      return Arrays.stream(values()).filter(severity -> severity.name().toLowerCase(Locale.ROOT).equals(text))
            .findFirst().orElseThrow(() -> new IllegalArgumentException("Unknown severity: " + text));
   }
}
