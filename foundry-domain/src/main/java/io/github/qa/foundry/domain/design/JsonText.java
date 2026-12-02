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
 * writes it; a value that is not an object (an array) gives none.
 */
final class JsonText {
   private final String json;
   private int position;

   private JsonText(String json) {
      this.json = json;
   }

   /** The members of a JSON object, by name, in their order. */
   static Optional<SequencedMap<String, ExampleValue>> members(ExampleValue value) {
      return new JsonText(value.json()).readMembers();
   }

   /** The elements of a JSON array, in their order. */
   static Optional<List<ExampleValue>> elements(ExampleValue value) {
      return new JsonText(value.json()).readElements();
   }

   /** The text as a JSON string. */
   static String quoted(String text) {
      StringBuilder quoted = new StringBuilder("\"");
      text.chars().forEach(character -> {
         if (character == '"' || character == '\\') {
            quoted.append('\\').append((char) character);
         } else if (character < ' ') {
            quoted.append(String.format("\\u%04x", character));
         } else {
            quoted.append((char) character);
         }
      });
      return quoted.append('"').toString();
   }

   private Optional<SequencedMap<String, ExampleValue>> readMembers() {
      if (!next('{')) {
         return Optional.empty();
      }
      SequencedMap<String, ExampleValue> members = new LinkedHashMap<>();
      if (!next('}')) {
         do {
            String name = readName();
            next(':');
            members.put(name, new ExampleValue(readValue()));
         } while (next(','));
      }
      return Optional.of(members);
   }

   private Optional<List<ExampleValue>> readElements() {
      if (!next('[')) {
         return Optional.empty();
      }
      List<ExampleValue> elements = new ArrayList<>();
      if (!next(']')) {
         do {
            elements.add(new ExampleValue(readValue()));
         } while (next(','));
      }
      return Optional.of(elements);
   }

   private boolean next(char expected) {
      skipSpaces();
      if (position < json.length() && json.charAt(position) == expected) {
         position++;
         return true;
      }
      return false;
   }

   private String readName() {
      skipSpaces();
      int start = position;
      skipString();
      return unquoted(json.substring(start, position));
   }

   /** The JSON text of the value that starts here, up to its end. */
   private String readValue() {
      skipSpaces();
      int start = position;
      int depth = 0;
      while (position < json.length()) {
         char character = json.charAt(position);
         if (character == '"') {
            skipString();
            continue;
         }
         if (character == '{' || character == '[') {
            depth++;
         } else if (character == '}' || character == ']') {
            if (depth == 0) {
               break;
            }
            depth--;
         } else if (character == ',' && depth == 0) {
            break;
         }
         position++;
      }
      return json.substring(start, position).strip();
   }

   private void skipString() {
      position++;
      while (position < json.length() && json.charAt(position) != '"') {
         position += json.charAt(position) == '\\' ? 2 : 1;
      }
      position++;
   }

   private void skipSpaces() {
      while (position < json.length() && Character.isWhitespace(json.charAt(position))) {
         position++;
      }
   }

   private static String unquoted(String quoted) {
      StringBuilder text = new StringBuilder();
      for (int index = 1; index < quoted.length() - 1; index++) {
         char character = quoted.charAt(index);
         if (character == '\\') {
            index++;
            char escaped = quoted.charAt(index);
            if (escaped == 'u') {
               text.append((char) Integer.parseInt(quoted.substring(index + 1, index + 5), 16));
               index += 4;
            } else {
               text.append(switch (escaped) {
                  case 'n' -> '\n';
                  case 't' -> '\t';
                  case 'r' -> '\r';
                  case 'b' -> '\b';
                  case 'f' -> '\f';
                  default -> escaped;
               });
            }
         } else {
            text.append(character);
         }
      }
      return text.toString();
   }
}
