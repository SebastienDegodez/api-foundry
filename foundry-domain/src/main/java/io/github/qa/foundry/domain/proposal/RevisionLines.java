package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.stream.Stream;

/**
 * The lines of the current and of the revised text of one file (E5.3). Beyond
 * {@value #LARGEST_TABLE} pairs of lines, the longest common sequence is not
 * searched: every current line is removed, then every revised line added, a
 * correct difference whose table would not fit in memory.
 */
record RevisionLines(List<String> current, List<String> revised) {
   static final long LARGEST_TABLE = 4_000_000L;

   RevisionLines {
      current = List.copyOf(current);
      revised = List.copyOf(revised);
   }

   /** Their differences, the longest common sequence kept when it fits. */
   LineDifferences differences() {
      if ((long) current.size() * revised.size() > LARGEST_TABLE) {
         return new LineDifferences(
               Stream.concat(each(current, LineChange.REMOVED), each(revised, LineChange.ADDED)).toList());
      }
      return new CommonLines(this).differences();
   }

   private static Stream<LineDifference> each(List<String> lines, LineChange change) {
      return lines.stream().map(text -> new LineDifference(change, text));
   }

   /** The text of a line at this position, in the text this change reads. */
   String lineAt(LineChange change, Position position) {
      return change.currentStep() == 1 ? current.get(position.current()) : revised.get(position.revised());
   }

   /** Whether both texts have a line at this position. */
   boolean bothHaveLinesAt(Position position) {
      return position.current() < current.size() && position.revised() < revised.size();
   }

   /** A position in both texts, counted from 0. */
   record Position(int current, int revised) {
      Position after(LineChange change) {
         return new Position(current + change.currentStep(), revised + change.revisedStep());
      }
   }
}
