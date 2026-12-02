package io.github.qa.foundry.domain.proposal;

/**
 * The value a person writes in place of another (E5.1), as JSON text
 * ({@code 0.10}, {@code "SOLD_OUT"}); a text that is not JSON is a string.
 * Never blank: removing a value is not a correction.
 */
public record CorrectedValue(String text) {
   public CorrectedValue {
      if (text == null || text.isBlank()) {
         throw new IllegalArgumentException("A correction writes a value");
      }
   }
}
