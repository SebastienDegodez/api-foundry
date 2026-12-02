package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * Whether a value the schema's type admits also keeps its constraints: a number
 * within its range, a text in its known format ({@code uuid}, {@code date},
 * {@code date-time}, {@code email}, {@code uri}, {@code ipv4}), matching its
 * pattern and within its length. An unknown format or an unreadable pattern
 * judges nothing.
 */
final class SchemaAcceptance {
   private static final Map<String, Pattern> FORMATS = Map.of("uuid",
         Pattern.compile("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"), "date",
         Pattern.compile("\\d{4}-\\d{2}-\\d{2}"), "date-time",
         Pattern.compile("\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}(:\\d{2}(\\.\\d+)?)?(Z|[+-]\\d{2}:\\d{2})"), "email",
         Pattern.compile("[^@\\s]+@[^@\\s]+\\.[^@\\s]+"), "uri", Pattern.compile("[a-zA-Z][a-zA-Z0-9+.-]*:\\S+"),
         "ipv4", Pattern.compile("((25[0-5]|2[0-4]\\d|1?\\d?\\d)\\.){3}(25[0-5]|2[0-4]\\d|1?\\d?\\d)"));

   private SchemaAcceptance() {
   }

   static boolean constraintsAdmit(SchemaSpec schema, ExampleValue value) {
      if (value.isNumber()) {
         return schema.range().admits(new BigDecimal(value.json()));
      }
      if (!value.isText()) {
         return true;
      }
      String text = value.text();
      return formatAdmits(schema.format(), text)
            && schema.compiledPattern().map(pattern -> pattern.matcher(text).find()).orElse(true)
            && schema.length().admits(text.length());
   }

   private static boolean formatAdmits(Optional<String> format, String text) {
      return format.map(FORMATS::get).map(pattern -> pattern.matcher(text).matches()).orElse(true);
   }
}
