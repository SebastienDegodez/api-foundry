package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.proposal.RevisionLines.Position;
import java.util.ArrayList;
import java.util.List;
import java.util.stream.Stream;

/**
 * The longest common sequence of lines of two texts, and the difference it
 * gives: the common lines kept, the others removed then added, in file order
 * (E5.3). {@code lengths[i][j]} is the length of the longest common sequence of
 * the current lines from {@code i} and the revised lines from {@code j}.
 */
final class CommonLines {
   private final RevisionLines lines;
   private final int[][] lengths;

   CommonLines(RevisionLines lines) {
      this.lines = lines;
      this.lengths = new int[lines.current().size() + 1][lines.revised().size() + 1];
      for (int current = lines.current().size() - 1; current >= 0; current--) {
         fillRow(current);
      }
   }

   LineDifferences differences() {
      List<LineDifference> differences = new ArrayList<>();
      Position position = new Position(0, 0);
      while (lines.bothHaveLinesAt(position)) {
         LineChange change = changeAt(position);
         differences.add(new LineDifference(change, lines.lineAt(change, position)));
         position = position.after(change);
      }
      Stream.concat(rest(lines.current(), position.current(), LineChange.REMOVED),
            rest(lines.revised(), position.revised(), LineChange.ADDED)).forEach(differences::add);
      return new LineDifferences(differences);
   }

   private void fillRow(int current) {
      String line = lines.current().get(current);
      for (int revised = lines.revised().size() - 1; revised >= 0; revised--) {
         lengths[current][revised] = line.equals(lines.revised().get(revised))
               ? lengths[current + 1][revised + 1] + 1
               : Math.max(lengths[current + 1][revised], lengths[current][revised + 1]);
      }
   }

   /**
    * Kept when both lines are equal; else removed first, as long as no common line
    * is lost.
    */
   private LineChange changeAt(Position position) {
      if (lines.current().get(position.current()).equals(lines.revised().get(position.revised()))) {
         return LineChange.UNCHANGED;
      }
      return lengths[position.current() + 1][position.revised()] >= lengths[position.current()][position.revised() + 1]
            ? LineChange.REMOVED
            : LineChange.ADDED;
   }

   private static Stream<LineDifference> rest(List<String> texts, int from, LineChange change) {
      return texts.subList(from, texts.size()).stream().map(text -> new LineDifference(change, text));
   }
}
