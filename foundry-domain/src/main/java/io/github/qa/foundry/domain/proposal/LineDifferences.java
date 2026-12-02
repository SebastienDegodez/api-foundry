package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.stream.Stream;

/** The lines of the difference between two texts, in file order (E5.3). */
public final class LineDifferences {
   private final List<LineDifference> lines;

   public LineDifferences(List<LineDifference> lines) {
      this.lines = List.copyOf(lines);
   }

   public Stream<LineDifference> stream() {
      return lines.stream();
   }

   /** How many lines the revised text adds. */
   public int added() {
      return count(LineChange.ADDED);
   }

   /** How many lines of the current text it removes. */
   public int removed() {
      return count(LineChange.REMOVED);
   }

   private int count(LineChange change) {
      return (int) lines.stream().filter(line -> line.change() == change).count();
   }
}
