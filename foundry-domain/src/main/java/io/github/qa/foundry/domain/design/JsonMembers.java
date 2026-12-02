package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;

/**
 * The members of a JSON object written as text, in order: each name as written
 * (with its quotes) and its value as text, unparsed. Enough to set or remove
 * one member without a JSON library (the domain is Java-only). Text that is not
 * an object has no member.
 */
final class JsonMembers {
   private final SequencedMap<String, String> members;

   private JsonMembers(SequencedMap<String, String> members) {
      this.members = members;
   }

   static JsonMembers of(String json) {
      SequencedMap<String, String> members = new LinkedHashMap<>();
      String text = json.strip();
      if (!text.startsWith("{")) {
         return new JsonMembers(members);
      }
      int at = skipSpaces(text, 1);
      while (at < text.length() && text.charAt(at) == '"') {
         int nameEnd = endOfString(text, at);
         int valueStart = skipSpaces(text, skipSpaces(text, nameEnd) + 1);
         int valueEnd = endOfValue(text, valueStart);
         members.put(text.substring(at, nameEnd), text.substring(valueStart, valueEnd).strip());
         at = skipSpaces(text, skipSpaces(text, valueEnd) + 1);
      }
      return new JsonMembers(members);
   }

   /** The JSON text of a member name: quoted, quotes and backslashes escaped. */
   static String quoted(String name) {
      return "\"" + name.replace("\\", "\\\\").replace("\"", "\\\"") + "\"";
   }

   Optional<String> member(String name) {
      return Optional.ofNullable(members.get(quoted(name)));
   }

   String with(String name, String value) {
      SequencedMap<String, String> changed = new LinkedHashMap<>(members);
      changed.put(quoted(name), value);
      return text(changed);
   }

   String without(String name) {
      SequencedMap<String, String> changed = new LinkedHashMap<>(members);
      changed.remove(quoted(name));
      return text(changed);
   }

   private static String text(Map<String, String> members) {
      return members.entrySet().stream().map(member -> member.getKey() + ":" + member.getValue())
            .collect(Collectors.joining(",", "{", "}"));
   }

   private static int skipSpaces(String text, int at) {
      int next = at;
      while (next < text.length() && Character.isWhitespace(text.charAt(next))) {
         next++;
      }
      return next;
   }

   /** The index just after the string that opens at {@code at}. */
   private static int endOfString(String text, int at) {
      int next = at + 1;
      while (text.charAt(next) != '"') {
         next += text.charAt(next) == '\\' ? 2 : 1;
      }
      return next + 1;
   }

   /**
    * The index just after the value that starts at {@code at}: a string, an object
    * or an array with what they nest, or a literal up to the next {@code ,} or
    * {@code }}.
    */
   private static int endOfValue(String text, int at) {
      int depth = 0;
      int next = at;
      while (next < text.length() && !endsValue(text.charAt(next), depth)) {
         char current = text.charAt(next);
         depth += depthChange(current);
         next = current == '"' ? endOfString(text, next) : next + 1;
      }
      return next;
   }

   /**
    * Whether this character, outside any string and at this depth, ends a value: a
    * {@code ,}, {@code }} or {@code ]} that closes nothing it opened.
    */
   private static boolean endsValue(char current, int depth) {
      return depth <= 0 && (current == ',' || current == '}' || current == ']');
   }

   /** How this character, outside any string, changes the nesting depth. */
   private static int depthChange(char current) {
      return switch (current) {
         case '{', '[' -> 1;
         case '}', ']' -> -1;
         default -> 0;
      };
   }
}
