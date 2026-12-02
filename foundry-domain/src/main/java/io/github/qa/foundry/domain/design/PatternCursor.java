package io.github.qa.foundry.domain.design;

/** A position in a pattern that reads it character by character. */
final class PatternCursor {
   private final String pattern;
   private int position;

   PatternCursor(String pattern) {
      this.pattern = pattern;
   }

   boolean atEnd() {
      return position >= pattern.length();
   }

   boolean at(char expected) {
      return !atEnd() && pattern.charAt(position) == expected;
   }

   /**
    * Whether a range dash comes next: a {@code -} followed by a character other
    * than the closing bracket of its class.
    */
   boolean atRangeDash() {
      return at('-') && position + 1 < pattern.length() && pattern.charAt(position + 1) != ']';
   }

   /** The next character, read; refused at the end of the pattern. */
   char next() {
      if (atEnd()) {
         throw new UnsupportedPattern();
      }
      return pattern.charAt(position++);
   }

   /** Reads the expected character when it comes next. */
   boolean skip(char expected) {
      boolean found = at(expected);
      position += found ? 1 : 0;
      return found;
   }

   /** Reads the expected text when it comes next. */
   boolean skip(String expected) {
      boolean found = pattern.startsWith(expected, position);
      position += found ? expected.length() : 0;
      return found;
   }

   void expect(char expected) {
      if (!skip(expected)) {
         throw new UnsupportedPattern();
      }
   }

   /** The text up to the closing character, both read. */
   String upTo(char closing) {
      int close = pattern.indexOf(closing, position);
      if (close < 0) {
         throw new UnsupportedPattern();
      }
      String text = pattern.substring(position, close);
      position = close + 1;
      return text;
   }
}
