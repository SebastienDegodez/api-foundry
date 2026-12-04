package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The values a team space proposes for promotion (E4.2): confirmed at least 3
 * times, never discarded, not held yet by a file of {@code .foundry/memory/},
 * the most confirmed first.
 */
class TeamMemoryTest {
   private static final LearnedValue CUSTOMER = learned("customer.id", "CUS-20931");
   private static final LearnedValue OTHER = learned("customer.id", "CUS-00000");
   private static final LearnedValue STATUS = learned("order.status", "SOLD_OUT");
   private static final MemoryFiles NONE = new MemoryFiles(List.of());

   @Test
   void aValueConfirmedThreeTimesIsProposedWithItsConfirmations() {
      TeamMemory memory = memory(confirmed(CUSTOMER, 3), confirmed(OTHER, 2));

      assertEquals(List.of(new MemoryProposal(CUSTOMER, new Confirmations(3))), memory.proposals(NONE));
      assertEquals(Optional.of(new MemoryProposal(CUSTOMER, new Confirmations(3))), memory.proposal(CUSTOMER, NONE));
      assertEquals(Optional.empty(), memory.proposal(OTHER, NONE));
   }

   // « dans 3 propositions »: one proposal corrected three times is one
   // confirmation
   @Test
   void aValueCountsOneConfirmationPerProposal() {
      TeamMemory memory = new TeamMemory(
            List.of(MemoryEntry.confirmed(CUSTOMER, "p1"), MemoryEntry.confirmed(CUSTOMER, "p1"),
                  MemoryEntry.confirmed(CUSTOMER, "p1"), MemoryEntry.confirmed(CUSTOMER, "p2")));

      assertEquals(List.of(), memory.proposals(NONE));
      assertEquals(List.of(new MemoryProposal(CUSTOMER, new Confirmations(3))),
            new TeamMemory(java.util.stream.Stream
                  .concat(memory.entries().stream(), java.util.stream.Stream.of(MemoryEntry.confirmed(CUSTOMER, "p3")))
                  .toList()).proposals(NONE));
   }

   @Test
   void aMarkWithoutProposalNamesNone() {
      assertEquals("", new MemoryMark(MemoryVerdict.CONFIRMED, null).proposal());
      assertEquals(MemoryVerdict.DISCARDED, MemoryEntry.discarded(CUSTOMER).verdict());
      assertEquals("p1", MemoryEntry.confirmed(CUSTOMER, "p1").proposal());
   }

   @Test
   void theMostConfirmedComeFirstThenByFieldAndValue() {
      List<MemoryEntry> entries = new ArrayList<>();
      entries.addAll(confirmed(OTHER, 3));
      entries.addAll(confirmed(STATUS, 4));
      entries.addAll(confirmed(CUSTOMER, 3));
      entries.addAll(confirmed(learned("address.zip", "ZZZ"), 3));
      Collections.reverse(entries);

      assertEquals(List.of(STATUS, learned("address.zip", "ZZZ"), OTHER, CUSTOMER),
            new TeamMemory(entries).proposals(NONE).stream().map(MemoryProposal::value).toList());
   }

   @Test
   void aDiscardedValueIsNeverProposedAgain() {
      List<MemoryEntry> entries = new ArrayList<>(confirmed(CUSTOMER, 3));
      entries.add(MemoryEntry.discarded(CUSTOMER));
      entries.addAll(confirmed(CUSTOMER, 2));
      TeamMemory memory = new TeamMemory(entries);

      assertEquals(List.of(), memory.proposals(NONE));
      assertTrue(memory.discards(CUSTOMER));
      assertFalse(memory.discards(OTHER));
   }

   @Test
   void aValueAFileOfTheMemoryHoldsForItsFieldIsNotProposed() {
      TeamMemory memory = memory(confirmed(CUSTOMER, 3), confirmed(STATUS, 3));
      MemoryFiles files = new MemoryFiles(
            List.of(new TeamDictionary(new DictionaryName("customers.yaml"), "Customer.Id", List.of("CUS-20931")),
                  new TeamDictionary(new DictionaryName("other.yaml"), "status", List.of("SOLD_OUT"))));

      assertEquals(List.of(STATUS), memory.proposals(files).stream().map(MemoryProposal::value).toList());
   }

   @Test
   void theFileOfAFieldIsTheFirstNamedAfterIt() {
      MemoryFiles files = new MemoryFiles(
            List.of(new TeamDictionary(new DictionaryName("a.yaml"), "status", List.of("x")),
                  new TeamDictionary(new DictionaryName("b.yaml"), "customer.id", List.of("CUS-1")),
                  new TeamDictionary(new DictionaryName("c.yaml"), "customer.id", List.of("CUS-2"))));

      assertEquals(Optional.of(new DictionaryName("b.yaml")), files.fileFor(new MemoryField("customer.id")));
      assertEquals(Optional.empty(), files.fileFor(new MemoryField("order.id")));
      assertFalse(files.hold(learned("status", "CUS-1")));
      assertTrue(files.hold(learned("customer.id", "CUS-2")));
   }

   // A file named after the field that holds another field is not overwritten
   @Test
   void aNewFileTakesTheFirstFreeNameOfItsField() {
      MemoryField status = new MemoryField("order.status");

      assertEquals(new DictionaryName("order.status.yaml"), NONE.newFileFor(status));
      assertEquals(new DictionaryName("order.status-3.yaml"),
            new MemoryFiles(List.of(new TeamDictionary(new DictionaryName("Order.Status.yaml"), "other", List.of("x")),
                  new TeamDictionary(new DictionaryName("order.status-2.yaml"), "another", List.of("y"))))
                  .newFileFor(status));
   }

   @Test
   void theThresholdIsThreeConfirmations() {
      assertEquals(new Confirmations(3), Confirmations.threshold());
      assertTrue(new Confirmations(3).reachThreshold());
      assertFalse(new Confirmations(2).reachThreshold());
   }

   @SafeVarargs
   private static TeamMemory memory(List<MemoryEntry>... confirmations) {
      return new TeamMemory(java.util.Arrays.stream(confirmations).flatMap(List::stream).toList());
   }

   private static List<MemoryEntry> confirmed(LearnedValue value, int times) {
      return java.util.stream.IntStream.range(0, times)
            .mapToObj(proposal -> MemoryEntry.confirmed(value, "proposal-" + proposal)).toList();
   }

   private static LearnedValue learned(String field, String value) {
      return LearnedValue.named(field, value).orElseThrow();
   }

   // The discards are shared with the values observed in traffic (E4.7): each
   // value once, in journal order, never a confirmed one
   @Test
   void givesEachDiscardedValueOnceInJournalOrder() {
      TeamMemory memory = new TeamMemory(List.of(MemoryEntry.discarded(STATUS), MemoryEntry.confirmed(CUSTOMER, "p1"),
            MemoryEntry.discarded(OTHER), MemoryEntry.discarded(STATUS)));

      assertEquals(List.of(STATUS, OTHER), memory.discarded());
   }
}
