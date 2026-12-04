package io.github.qa.foundry.domain.teamcontext;

import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * What a team space remembers of the values it learned while reviewing (E4.2,
 * PRD H1): its confirmations and discards, in journal order. A value is
 * proposed for promotion once confirmed in {@value Confirmations#THRESHOLD}
 * proposals, as long as it was never discarded and no memory file holds it yet;
 * a discarded value is never proposed again.
 */
public record TeamMemory(List<MemoryEntry> entries) {
   private static final Comparator<MemoryProposal> ORDER = Comparator
         .comparingInt((MemoryProposal proposal) -> -proposal.confirmations().count())
         .thenComparing(proposal -> proposal.value().field().name())
         .thenComparing(proposal -> proposal.value().value().text());

   public TeamMemory {
      entries = List.copyOf(entries);
   }

   /** The values proposed for promotion, the most confirmed first. */
   public List<MemoryProposal> proposals(MemoryFiles promoted) {
      Map<LearnedValue, Long> confirmed = entries.stream().filter(entry -> entry.is(MemoryVerdict.CONFIRMED))
            .collect(Collectors.groupingBy(MemoryEntry::value, LinkedHashMap::new,
                  Collectors.collectingAndThen(Collectors.mapping(MemoryEntry::proposal, Collectors.toSet()),
                        proposals -> (long) proposals.size())));
      return confirmed.entrySet().stream()
            .map(counted -> new MemoryProposal(counted.getKey(), new Confirmations(counted.getValue().intValue())))
            .filter(proposal -> proposal.confirmations().reachThreshold())
            .filter(proposal -> !discards(proposal.value())).filter(proposal -> !promoted.hold(proposal.value()))
            .sorted(ORDER).toList();
   }

   /** The proposal of this value; none when it is not proposed. */
   public Optional<MemoryProposal> proposal(LearnedValue value, MemoryFiles promoted) {
      return proposals(promoted).stream().filter(proposal -> proposal.value().equals(value)).findFirst();
   }

   /**
    * The values discarded for good, each once, in journal order: the team memory
    * and the values observed in traffic propose none of them (E4.2, E4.7).
    */
   public List<LearnedValue> discarded() {
      return entries.stream().filter(entry -> entry.is(MemoryVerdict.DISCARDED)).map(MemoryEntry::value).distinct()
            .toList();
   }

   /** Whether this value was discarded for good. */
   public boolean discards(LearnedValue value) {
      return entries.stream().filter(entry -> entry.is(MemoryVerdict.DISCARDED)).map(MemoryEntry::value)
            .anyMatch(value::equals);
   }
}
