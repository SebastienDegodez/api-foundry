package io.github.qa.foundry.domain.contract;

import java.util.Arrays;
import java.util.Locale;
import java.util.stream.Collectors;

/**
 * A parameter or property name as written ({@code orderId}) and the place of
 * its first use (E1.9).
 */
public record PropertyName(String spelling, Location location) {
   private static final String WORD_BOUNDARY = "[_\\-\\s.]+|(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])";

   public PropertyName {
      if (spelling.isBlank()) {
         throw new IllegalArgumentException("A name is not blank");
      }
   }

   /**
    * The words it reads, lower-case, split on case changes, {@code _} and
    * {@code -}: {@code orderId} and {@code order_id} both read {@code order id}.
    */
   public String words() {
      return Arrays.stream(spelling.split(WORD_BOUNDARY)).filter(word -> !word.isEmpty())
            .map(word -> word.toLowerCase(Locale.ROOT)).collect(Collectors.joining(" "));
   }
}
