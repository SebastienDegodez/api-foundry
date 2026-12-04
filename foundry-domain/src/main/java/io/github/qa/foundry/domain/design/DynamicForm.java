package io.github.qa.foundry.domain.design;

import java.time.LocalDate;
import java.time.OffsetDateTime;
import java.time.format.DateTimeParseException;
import java.util.Arrays;
import java.util.Optional;
import java.util.Set;
import java.util.function.Function;
import java.util.stream.IntStream;

/**
 * The form of an observed text that may change at every call, and the Microcks
 * expression that serves a new one each time (E2.14): a date and time, a date,
 * a UUID, a nonce, the latter only for a field whose schema lets any random
 * text of its length through. Traffic is untrusted: only a JSON string of at
 * most {@value #LONGEST} characters has a form, told by its characters or by
 * {@code java.time} parsing, whose failure only means « not this form »; no
 * pattern of a contract is run on it.
 */
enum DynamicForm {
   DATE_TIME {
      @Override
      boolean recognises(String text) {
         return text.length() >= 20 && text.length() <= 40 && text.indexOf('T') == 10
               && parses(text, OffsetDateTime::parse);
      }

      @Override
      Optional<ExampleValue> expressionFor(String first, SchemaSpec schema) {
         return Optional.of(ExampleValue.ofText("{{ now(yyyy-MM-dd'T'HH:mm:ss'Z') }}"));
      }
   },
   DATE {
      @Override
      boolean recognises(String text) {
         return text.length() == 10 && parses(text, LocalDate::parse);
      }

      @Override
      Optional<ExampleValue> expressionFor(String first, SchemaSpec schema) {
         return Optional.of(ExampleValue.ofText("{{ now(yyyy-MM-dd) }}"));
      }
   },
   UUID {
      private static final Set<Integer> DASHES = Set.of(8, 13, 18, 23);

      @Override
      boolean recognises(String text) {
         return text.length() == 36 && IntStream.range(0, text.length()).allMatch(
               at -> DASHES.contains(at) ? text.charAt(at) == '-' : Character.digit(text.charAt(at), 16) >= 0);
      }

      @Override
      Optional<ExampleValue> expressionFor(String first, SchemaSpec schema) {
         return Optional.of(ExampleValue.ofText("{{ uuid() }}"));
      }
   },
   NONCE {
      private static final String SIGNS = "-_+/=";

      @Override
      boolean recognises(String text) {
         return text.length() >= 16
               && text.chars().allMatch(character -> isAsciiLetterOrDigit(character) || SIGNS.indexOf(character) >= 0)
               && text.chars().anyMatch(Character::isDigit) && text.chars().anyMatch(Character::isLetter);
      }

      @Override
      Optional<ExampleValue> expressionFor(String first, SchemaSpec schema) {
         return Optional.of(first.length()).filter(length -> admitsAnyText(schema, length))
               .map(length -> ExampleValue.ofText("{{ randomString(" + length + ") }}"));
      }
   },
   NONE {
      @Override
      boolean recognises(String text) {
         return false;
      }

      @Override
      Optional<ExampleValue> expressionFor(String first, SchemaSpec schema) {
         return Optional.empty();
      }
   };

   /** The longest text that has a form. */
   static final int LONGEST = 128;

   /** The form of an observed value, {@code NONE} for any other. */
   static DynamicForm of(ExampleValue value) {
      String text = boundedText(value).orElse("");
      return Arrays.stream(values()).filter(form -> form.recognises(text)).findFirst().orElse(NONE);
   }

   /** Whether that value has this form, which is one of the table. */
   boolean holds(ExampleValue value) {
      return this != NONE && of(value) == this;
   }

   /**
    * The Microcks expression of a field of that schema whose first value is that
    * one.
    */
   Optional<ExampleValue> expressionOf(ExampleValue first, SchemaSpec schema) {
      return boundedText(first).flatMap(text -> expressionFor(text, schema));
   }

   abstract boolean recognises(String text);

   abstract Optional<ExampleValue> expressionFor(String first, SchemaSpec schema);

   /** The text of a JSON string of at most {@value #LONGEST} characters. */
   private static Optional<String> boundedText(ExampleValue value) {
      return Optional.of(value).filter(json -> json.json().length() <= LONGEST + 2).filter(ExampleValue::isText)
            .map(ExampleValue::text).filter(text -> !text.isEmpty());
   }

   /**
    * Whether any random text of that length fits the schema: one that declares no
    * pattern, which is never run, no enumeration and no format, and whose length
    * range admits it.
    */
   private static boolean admitsAnyText(SchemaSpec schema, int length) {
      return schema.pattern().isEmpty() && !schema.enumeration().enumerates() && schema.format().isEmpty()
            && schema.length().admits(length);
   }

   private static boolean isAsciiLetterOrDigit(int character) {
      return character < 128 && Character.isLetterOrDigit(character);
   }

   private static boolean parses(String text, Function<String, ?> parser) {
      try {
         return parser.apply(text) != null;
      } catch (DateTimeParseException notThisForm) {
         return false;
      }
   }
}
