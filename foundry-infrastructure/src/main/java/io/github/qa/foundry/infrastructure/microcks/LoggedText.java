package io.github.qa.foundry.infrastructure.microcks;

/**
 * Text read from Microcks, made safe for one log line: a control character (a
 * carriage return, a line feed, a tab, an escape...) or a Unicode line or
 * paragraph separator becomes {@code ?}, so a name never forges a log line.
 */
final class LoggedText {
   private LoggedText() {
   }

   static String printable(String text) {
      return String.valueOf(text).replaceAll("[\\p{Cntrl}\\u0080-\\u009F\\u2028\\u2029]", "?");
   }
}
