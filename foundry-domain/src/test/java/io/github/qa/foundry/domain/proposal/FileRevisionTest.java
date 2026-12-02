package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The line difference of a revised file: the longest common sequence of lines
 * kept, the other lines removed then added, in file order (E5.3).
 */
class FileRevisionTest {

   @Test
   void aValueAddedAtTheEndIsOneAddedLine() {
      LineDifferences differences = new FileRevision("name\nMillefeuille\nEclair\nReligieuse\n",
            "name\nMillefeuille\nEclair\nReligieuse\nParis-Brest\n").differences();

      assertEquals(
            List.of(kept("name"), kept("Millefeuille"), kept("Eclair"), kept("Religieuse"), added("Paris-Brest")),
            differences.stream().toList());
      assertEquals(1, differences.added());
      assertEquals(0, differences.removed());
   }

   @Test
   void aChangedLineIsRemovedThenAdded() {
      LineDifferences differences = new FileRevision("seed: 4211\nconfidenceThreshold: 0.80\nprLanguage: fr\n",
            "seed: 4211\nconfidenceThreshold: 0.90\nprLanguage: fr\n").differences();

      assertEquals(List.of(kept("seed: 4211"), removed("confidenceThreshold: 0.80"), added("confidenceThreshold: 0.90"),
            kept("prLanguage: fr")), differences.stream().toList());
      assertEquals(1, differences.added());
      assertEquals(1, differences.removed());
   }

   @Test
   void keepsTheLongestCommonSequenceOfLines() {
      LineDifferences differences = new FileRevision("a\nb\nc\nd\n", "b\nx\nd\ny\n").differences();

      assertEquals(List.of(removed("a"), kept("b"), removed("c"), added("x"), kept("d"), added("y")),
            differences.stream().toList());
   }

   @Test
   void prefersAnAddedLineWhenRemovingWouldLoseACommonOne() {
      LineDifferences differences = new FileRevision("b\nc\n", "a\nb\nc\n").differences();

      assertEquals(List.of(added("a"), kept("b"), kept("c")), differences.stream().toList());
   }

   @Test
   void removedLinesAtTheEndAreRemoved() {
      LineDifferences differences = new FileRevision("a\nb\nc\n", "a\n").differences();

      assertEquals(List.of(kept("a"), removed("b"), removed("c")), differences.stream().toList());
      assertEquals(2, differences.removed());
   }

   @Test
   void anEmptyFileGetsOnlyAddedLines() {
      assertEquals(List.of(added("confidenceThreshold: 0.90")),
            new FileRevision("", "confidenceThreshold: 0.90\n").differences().stream().toList());
   }

   @Test
   void keepsTheLinesBothTextsBeginAndEndWith() {
      LineDifferences differences = new FileRevision("a\nb\nc\nd\ne\n", "a\nb\nx\nd\ne\n").differences();

      assertEquals(List.of(kept("a"), kept("b"), removed("c"), added("x"), kept("d"), kept("e")),
            differences.stream().toList());
   }

   @Test
   void theCommonEndNeverTakesALineTheCommonStartKept() {
      assertEquals(List.of(kept("a"), kept("a"), added("a")),
            new FileRevision("a\na\n", "a\na\na\n").differences().stream().toList());
   }

   // A line difference cannot show a change of line endings: such a revision
   // changes no line
   @Test
   void aRevisionOfOnlyTheLineEndingsChangesNothing() {
      assertTrue(new FileRevision("name\r\nEclair\r\n", "name\nEclair\n").changesNothing());
      assertEquals(List.of(kept("name"), kept("Eclair")),
            new FileRevision("name\r\nEclair\r\n", "name\nEclair\n").differences().stream().toList());
   }

   @Test
   void aRevisionOfOnlyTheFinalLineEndingChangesNothing() {
      assertTrue(new FileRevision("name\nEclair\n", "name\nEclair").changesNothing());
   }

   @Test
   void aRevisionOfALineChangesSomething() {
      assertFalse(new FileRevision("name\r\nEclair\r\n", "name\r\nEclair\r\nParis-Brest\r\n").changesNothing());
   }

   // Beyond 4,000,000 pairs of lines between the common start and end, every
   // current line is removed then every revised line added: a correct difference
   // whose table would not fit in memory
   @Test
   void aChangeTooLargeForTheCommonSequenceRemovesThenAddsItsLines() {
      String current = numbered("old", 2001);
      String revised = numbered("new", 2000);

      LineDifferences differences = new FileRevision("head\n" + current + "tail\n", "head\n" + revised + "tail\n")
            .differences();

      assertEquals(2001, differences.removed());
      assertEquals(2000, differences.added());
      assertEquals(kept("head"), differences.stream().findFirst().orElseThrow());
      assertEquals(removed("old 0"), differences.stream().skip(1).findFirst().orElseThrow());
      assertEquals(added("new 0"), differences.stream().skip(2002).findFirst().orElseThrow());
      assertEquals(kept("tail"), differences.stream().reduce((first, second) -> second).orElseThrow());
   }

   @Test
   void aChangeOfExactlyTheLargestTableStillKeepsItsCommonLines() {
      LineDifferences differences = new FileRevision(numbered("line", 1999) + "same\n",
            "same\n" + numbered("other", 1999)).differences();

      assertEquals(List.of(kept("same")),
            differences.stream().filter(line -> line.change() == LineChange.UNCHANGED).toList());
   }

   private static String numbered(String word, int count) {
      return IntStream.range(0, count).mapToObj(index -> word + " " + index + "\n").collect(Collectors.joining());
   }

   private static LineDifference kept(String text) {
      return new LineDifference(LineChange.UNCHANGED, text);
   }

   private static LineDifference added(String text) {
      return new LineDifference(LineChange.ADDED, text);
   }

   private static LineDifference removed(String text) {
      return new LineDifference(LineChange.REMOVED, text);
   }
}
