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
