package io.github.qa.foundry.domain.design;

/**
 * A position in a JSON text that reads it token by token: a punctuation, a
 * string, a whole value up to the comma or the bracket that ends it.
 */
final class JsonCursor {
   private static final String OPENING = "{[";
   private static final String CLOSING = "}]";
   private static final String VALUE_ENDS = ",}]";

   private final String json;
   private int position;

   JsonCursor(String json) {
      this.json = json;
   }

   /** Skips the expected punctuation, after any space, when it comes next. */
   boolean next(char expected) {
      skipSpaces();
      boolean found = position < json.length() && json.charAt(position) == expected;
      position += found ? 1 : 0;
      return found;
   }

   /** The string that starts here, quotes and escapes kept. */
   String readString() {
      skipSpaces();
      int start = position;
      skipString();
      return json.substring(start, position);
   }

   /** The JSON text of the value that starts here, up to its end. */
   String readValue() {
      skipSpaces();
      int start = position;
      int depth = 0;
      while (insideValue(depth)) {
         depth += consume();
      }
      return json.substring(start, position).strip();
   }

   private boolean insideValue(int depth) {
      return position < json.length() && (depth > 0 || VALUE_ENDS.indexOf(json.charAt(position)) < 0);
   }

   /** Moves past one character or one string; how much deeper it goes. */
   private int consume() {
      char character = json.charAt(position);
      if (character == '"') {
         skipString();
         return 0;
      }
      position++;
      return depthChange(character);
   }

   private static int depthChange(char character) {
      if (OPENING.indexOf(character) >= 0) {
         return 1;
      }
      if (CLOSING.indexOf(character) >= 0) {
         return -1;
      }
      return 0;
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
}
