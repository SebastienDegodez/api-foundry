package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * One file as it is and as an edit revises it (E5.3): its current and its
 * revised text. Lines are compared without their endings.
 */
public record FileRevision(DocumentText current, DocumentText revised) {
   public FileRevision(String current, String revised) {
      this(new DocumentText(current), new DocumentText(revised));
   }

   /**
    * The lines the revision keeps, removes and adds, in file order: the lines both
    * texts begin and end with are kept, and the longest common sequence of the
    * lines between them (E5.3).
    */
   public LineDifferences differences() {
      List<String> currentLines = current.value().lines().toList();
      List<String> revisedLines = revised.value().lines().toList();
      int prefix = commonPrefix(currentLines, revisedLines);
      int suffix = commonSuffix(currentLines.subList(prefix, currentLines.size()),
            revisedLines.subList(prefix, revisedLines.size()));
      RevisionLines middle = new RevisionLines(currentLines.subList(prefix, currentLines.size() - suffix),
            revisedLines.subList(prefix, revisedLines.size() - suffix));
      return new LineDifferences(Stream
            .of(kept(currentLines.subList(0, prefix)), middle.differences().stream(),
                  kept(currentLines.subList(currentLines.size() - suffix, currentLines.size())))
            .flatMap(lines -> lines).toList());
   }

   /**
    * Whether the revision changes no line: the same text, or the same lines with
    * other line endings or another final line ending, which a line difference
    * cannot show (E5.3).
    */
   boolean changesNothing() {
      return current.value().lines().toList().equals(revised.value().lines().toList());
   }

   private static int commonPrefix(List<String> first, List<String> second) {
      return (int) IntStream.range(0, Math.min(first.size(), second.size()))
            .takeWhile(index -> first.get(index).equals(second.get(index))).count();
   }

   private static int commonSuffix(List<String> first, List<String> second) {
      return (int) IntStream.range(0, Math.min(first.size(), second.size()))
            .takeWhile(index -> first.get(first.size() - 1 - index).equals(second.get(second.size() - 1 - index)))
            .count();
   }

   private static Stream<LineDifference> kept(List<String> lines) {
      return lines.stream().map(text -> new LineDifference(LineChange.UNCHANGED, text));
   }
}
