package io.github.qa.foundry.domain.teamcontext;

import java.util.List;
import java.util.stream.IntStream;

/**
 * The text of a dictionary as a person edited it (E5.3). It holds no blank
 * line: the first one is refused with {@link DictionaryLineEmpty}, naming its
 * number from 1; the end of the last line is not a line.
 */
public record DictionaryText(String value) {
   /** This text, refused at its first blank line. */
   public DictionaryText checkedFor(DictionaryName name) {
      List<String> lines = value.lines().toList();
      IntStream.range(0, lines.size()).filter(index -> lines.get(index).isBlank()).findFirst().ifPresent(index -> {
         throw new DictionaryLineEmpty(name, index + 1);
      });
      return this;
   }
}
