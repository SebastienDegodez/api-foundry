package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * A value of an example, written as JSON text: a body, a parameter or a part of
 * either.
 */
public record ExampleValue(String json) {
   private static final String QUOTE = "\"";
   private static final Pattern NUMBER = Pattern.compile("-?\\d+(\\.\\d+)?([eE][+-]?\\d+)?");

   /** A JSON string holding that text. */
   static ExampleValue ofText(String text) {
      return new ExampleValue(QUOTE + text.replace("\\", "\\\\").replace(QUOTE, "\\\"") + QUOTE);
   }

   boolean isNumber() {
      return NUMBER.matcher(json).matches();
   }

   boolean isText() {
      return json.length() > 1 && json.startsWith(QUOTE) && json.endsWith(QUOTE);
   }

   /** The text of a JSON string, as written between its quotes; else the JSON. */
   String text() {
      return isText() ? json.substring(1, json.length() - 1) : json;
   }
}
