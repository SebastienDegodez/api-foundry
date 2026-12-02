package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Reads the JSON text of a declared example one level deep, with no library:
 * the members of an object, the elements of an array, each kept as JSON text.
 * Writes a text as a JSON string. The text is well-formed: the contract reader
 * writes it; a value of another kind gives none.
 */
final class JsonText {
   private JsonText() {
   }

   /** The members of a JSON object, by name, in their order. */
   static Optional<SequencedMap<String, ExampleValue>> members(ExampleValue value) {
      JsonCursor cursor = new JsonCursor(value.json());
      if (!cursor.next('{')) {
         return Optional.empty();
      }
      SequencedMap<String, ExampleValue> members = new LinkedHashMap<>();
      boolean more = !cursor.next('}');
      while (more) {
         String name = JsonStrings.unquoted(cursor.readString());
         cursor.next(':');
         members.put(name, new ExampleValue(cursor.readValue()));
         more = cursor.next(',');
      }
      return Optional.of(members);
   }

   /** The elements of a JSON array, in their order. */
   static Optional<List<ExampleValue>> elements(ExampleValue value) {
      JsonCursor cursor = new JsonCursor(value.json());
      if (!cursor.next('[')) {
         return Optional.empty();
      }
      List<ExampleValue> elements = new ArrayList<>();
      boolean more = !cursor.next(']');
      while (more) {
         elements.add(new ExampleValue(cursor.readValue()));
         more = cursor.next(',');
      }
      return Optional.of(elements);
   }

   /** The text as a JSON string. */
   static String quoted(String text) {
      return JsonStrings.quoted(text);
   }
}
