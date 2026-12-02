package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Seed;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.text.Normalizer;
import java.time.LocalDate;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Random;
import java.util.UUID;

/**
 * Rank 5 of PRD §9, {@code generators.format} v1: a realistic, fictitious value
 * from the field's pattern, format, name or numeric range, in this order, as
 * the v1 table of §9 lists them. Each value is drawn from a random derived from
 * the team's seed, the algorithm and the field (operation and path), never from
 * a clock: the same seed gives the same values (§11 Reproductibilité). A field
 * it does not recognise gets no value; the next rank is asked.
 */
final class FormatGenerators implements ValueSource {
   static final AlgorithmRef ALGORITHM = new AlgorithmRef("generators.format", 1);
   private static final ValueOrigin ORIGIN = ValueOrigin.generatedBy(ALGORITHM);
   private static final LocalDate DATE_WINDOW_START = LocalDate.of(2026, 1, 1);
   private static final int DATE_WINDOW_DAYS = 365;

   private final Seed seed;
   private final ValueLanguage language;

   FormatGenerators(Seed seed, ValueLanguage language) {
      this.seed = seed;
      this.language = language;
   }

   @Override
   public ValueRank rank() {
      return ValueRank.GENERATORS;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      SchemaSpec schema = field.schema();
      SchemaType type = schema.structure().type();
      Random random = random(field);
      Optional<String> json = type.isText() ? text(field, schema, random) : Optional.empty();
      return json.or(() -> NumberValues.within(type, schema.constraints().range(), random))
            .map(value -> new ResolvedValue(new ExampleValue(value), ORIGIN));
   }

   private Optional<String> text(ValueField field, SchemaSpec schema, Random random) {
      return schema.constraints().pattern().flatMap(pattern -> PatternValues.matching(pattern, random))
            .or(() -> byFormat(schema.structure().type().format(), field, random))
            .or(() -> byName(normalized(field.name()), random)).map(JsonText::quoted);
   }

   private Optional<String> byFormat(String format, ValueField field, Random random) {
      if (format == null) {
         return Optional.empty();
      }
      return switch (format) {
         case "email" -> Optional.of(email(random));
         case "uuid" -> Optional.of(uuid(random));
         case "date" -> Optional.of(date(random).toString());
         case "date-time" -> Optional.of(dateTime(random));
         case "uri" ->
            Optional.of("https://example.com/" + normalized(field.name()) + "/" + (1000 + random.nextInt(9000)));
         case "ipv4" -> Optional.of("192.0.2." + (1 + random.nextInt(254)));
         default -> Optional.empty();
      };
   }

   private Optional<String> byName(String name, Random random) {
      if (name.contains("email")) {
         return Optional.of(email(random));
      }
      if (name.contains("iban")) {
         return Optional.of(CheckDigits.frenchIban(random));
      }
      if (name.contains("siret")) {
         return Optional.of(CheckDigits.siret(random));
      }
      if (name.contains("siren")) {
         return Optional.of(CheckDigits.siren(random));
      }
      if (name.contains("phone")) {
         return Optional.of(phone(random));
      }
      if (name.contains("firstname")) {
         return Optional.of(pick(language.firstNames(), random));
      }
      if (name.contains("lastname")) {
         return Optional.of(pick(language.lastNames(), random));
      }
      if (name.contains("zip") || name.contains("postalcode")) {
         return Optional.of(postalCode(random));
      }
      if (name.contains("country")) {
         return Optional.of(language.country());
      }
      if (name.contains("currency")) {
         return Optional.of(language.currency());
      }
      return Optional.empty();
   }

   /**
    * {@code lea.durand@example.com}: names of the space's language, domain
    * reserved for examples.
    */
   private String email(Random random) {
      return ascii(pick(language.firstNames(), random)) + "." + ascii(pick(language.lastNames(), random))
            + "@example.com";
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

   /**
    * France: the fictitious range 01 99 00; United States: 555-0100 to 555-0199.
    */
   private String phone(Random random) {
      if (language == ValueLanguage.FR) {
         return String.format(Locale.ROOT, "+33 1 99 00 %02d %02d", random.nextInt(100), random.nextInt(100));
      }
      return String.format(Locale.ROOT, "+1 202 555 01%02d", random.nextInt(100));
   }

   /** Five digits; in France a department from 01 to 95, Corsica (20) left out. */
   private String postalCode(Random random) {
      if (language == ValueLanguage.FR) {
         int department = 1 + random.nextInt(94);
         return String.format(Locale.ROOT, "%02d%03d", department >= 20 ? department + 1 : department,
               random.nextInt(1000));
      }
      return String.format(Locale.ROOT, "%05d", 10000 + random.nextInt(90000));
   }

   private static String pick(List<String> values, Random random) {
      return values.get(random.nextInt(values.size()));
   }

   private static String ascii(String name) {
      return Normalizer.normalize(name, Normalizer.Form.NFD).replaceAll("\\p{M}", "").toLowerCase(Locale.ROOT);
   }

   /**
    * The field name in lower case, letters and digits only: {@code postal_code} is
    * {@code postalcode}.
    */
   private static String normalized(String name) {
      return name.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]", "");
   }

   private Random random(ValueField field) {
      String input = String.join("\n", seed.value(), ALGORITHM.text(), field.operation().value(), field.path().text());
      try {
         byte[] digest = MessageDigest.getInstance("SHA-256").digest(input.getBytes(StandardCharsets.UTF_8));
         return new Random(ByteBuffer.wrap(digest).getLong());
      } catch (NoSuchAlgorithmException impossible) {
         // Every Java platform implements SHA-256.
         throw new IllegalStateException(impossible);
      }
   }
}
