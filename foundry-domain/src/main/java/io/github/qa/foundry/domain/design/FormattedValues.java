package io.github.qa.foundry.domain.design;

import java.time.LocalDate;
import java.util.Locale;
import java.util.Optional;
import java.util.Random;
import java.util.UUID;

/**
 * The text of a declared format: {@code email}, {@code uuid}, {@code date},
 * {@code date-time}, {@code uri}, {@code ipv4}; dates within 2026, addresses of
 * the ranges reserved for examples ({@code example.com}, {@code 192.0.2.0/24}).
 */
final class FormattedValues {
   private static final LocalDate DATE_WINDOW_START = LocalDate.of(2026, 1, 1);
   private static final int DATE_WINDOW_DAYS = 365;

   private final PersonNames names;

   FormattedValues(PersonNames names) {
      this.names = names;
   }

   Optional<String> valueOf(Optional<String> format, String fieldName, Random random) {
      return format.flatMap(declared -> switch (declared) {
         case "email" -> Optional.of(names.email(random));
         case "uuid" -> Optional.of(uuid(random));
         case "date" -> Optional.of(date(random).toString());
         case "date-time" -> Optional.of(dateTime(random));
         case "uri" -> Optional.of("https://example.com/" + fieldName + "/" + (1000 + random.nextInt(9000)));
         case "ipv4" -> Optional.of("192.0.2." + (1 + random.nextInt(254)));
         default -> Optional.empty();
      });
   }

   /** A version 4 UUID made of the random's bits. */
   private static String uuid(Random random) {
      long high = (random.nextLong() & 0xFFFF_FFFF_FFFF_0FFFL) | 0x0000_0000_0000_4000L;
      long low = (random.nextLong() & 0x3FFF_FFFF_FFFF_FFFFL) | 0x8000_0000_0000_0000L;
      return new UUID(high, low).toString();
   }

   private static LocalDate date(Random random) {
      return DATE_WINDOW_START.plusDays(random.nextInt(DATE_WINDOW_DAYS));
   }

   /** A working hour of a day of the window, on a quarter hour, in UTC. */
   private static String dateTime(Random random) {
      LocalDate day = date(random);
      return String.format(Locale.ROOT, "%sT%02d:%02d:00Z", day, 8 + random.nextInt(10), 15 * random.nextInt(4));
   }
}
