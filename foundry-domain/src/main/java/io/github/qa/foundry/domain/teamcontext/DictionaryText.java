package io.github.qa.foundry.domain.teamcontext;

import java.util.List;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The text of a dictionary as a person edited it (E5.3). It holds no blank
 * line: the first one is refused with {@link DictionaryLineEmpty}, naming its
 * number from 1; the end of the last line is not a line. It is written with the
 * line endings of the file it revises, so that an edit changes only the lines
 * the person changed.
 */
public record DictionaryText(String value) {
   private static final String WINDOWS_ENDING = "\r\n";
   private static final String ENDING = "\n";
   private static final String CSV = ".csv";
   private static final String QUOTE = "\"";

   /**
    * This dictionary with the value added as its last line (E4.7): in a CSV, one
    * line, between double quotes when it holds a comma or a double quote or begins
    * or ends with a space ({@code ""} for a double quote); in a YAML dictionary,
    * one more list item written like its last one, as a promotion to the team
    * memory writes it ({@link MemoryText}). Every other byte is kept: a CSV line
    * ends as the last ended line of the file does.
    */
   public DictionaryText adding(DictionaryName name, MemoryValue added) {
      if (name.value().endsWith(CSV)) {
         String ending = lastEnding();
         String body = value.isEmpty() || value.endsWith(ENDING) ? value : value + ending;
         return new DictionaryText(body + cell(added.text()) + ending);
      }
      return new DictionaryText(new MemoryText(value).adding(added).value());
   }

   /** The ending of its last ended line: {@code \r\n} or {@code \n}. */
   private String lastEnding() {
      int last = value.lastIndexOf(ENDING);
      return last > 0 && value.startsWith(WINDOWS_ENDING, last - 1) ? WINDOWS_ENDING : ENDING;
   }

   private static String cell(String text) {
      boolean quoted = text.contains(",") || text.contains(QUOTE) || !text.equals(text.strip());
      return quoted ? QUOTE + text.replace(QUOTE, QUOTE + QUOTE) + QUOTE : text;
   }

   /** This text, refused at its first blank line. */
   public DictionaryText checkedFor(DictionaryName name) {
      List<String> lines = value.lines().toList();
      IntStream.range(0, lines.size()).filter(index -> lines.get(index).isBlank()).findFirst().ifPresent(index -> {
         throw new DictionaryLineEmpty(name, index + 1);
      });
      return this;
   }

   /**
    * Its lines written as the current file writes its own: with {@code \r\n} when
    * the current file has one, {@code \n} otherwise, and with a final line ending
    * unless the current file ends without one.
    */
   public DictionaryText writtenLike(String current) {
      String ending = current.contains(WINDOWS_ENDING) ? WINDOWS_ENDING : ENDING;
      String last = current.isEmpty() || current.endsWith(ENDING) ? ending : "";
      return new DictionaryText(
            value.lines().map(line -> line + ending).collect(Collectors.joining()).replaceFirst(ending + "\\z", last));
   }
}
