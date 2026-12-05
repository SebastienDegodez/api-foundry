package io.github.qa.foundry.application.proposal.command;

/**
 * A text as a log line may hold it: every control character, line breaks
 * included, written as its {@code \\uXXXX} escape, so that a value a caller
 * chose never forges a line of its own.
 */
public final class Printable {
   private Printable() {
   }

   public static String of(String text) {
      StringBuilder printable = new StringBuilder();
      String.valueOf(text).codePoints()
            .forEach(character -> printable
                  .append(Character.isISOControl(character) || character == 0x2028 || character == 0x2029
                        ? String.format("\\u%04x", character)
                        : Character.toString(character)));
      return printable.toString();
   }
}
