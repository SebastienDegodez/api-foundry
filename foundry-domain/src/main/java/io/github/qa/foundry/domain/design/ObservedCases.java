package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.function.Function;
import java.util.stream.Stream;

/**
 * The classes of the observed calls of one contract, in the order they first
 * appear (E2.16): at most {@value ObservedCalls#CANDIDATE_LIMIT}, each with its
 * candidate numbered {@code traffic-N} per operation and the calls it stands
 * for.
 */
public final class ObservedCases {
   private final SequencedMap<CaseKey, ObservedCase> cases;
   private final LeftOutCalls leftOut;

   ObservedCases() {
      this(new LinkedHashMap<>(), new LeftOutCalls());
   }

   private ObservedCases(SequencedMap<CaseKey, ObservedCase> cases, LeftOutCalls leftOut) {
      this.cases = cases;
      this.leftOut = leftOut;
   }

   /**
    * Counts a call of its class; a new class takes the candidate the call gives
    * under its name, numbered {@code traffic-N} after the classes its operation
    * already has, unless the contract already has the most classes it keeps: the
    * call is then counted as left out. The class follows the values the call gave
    * its fields (E2.14).
    */
   void count(CaseReading reading, Function<ExampleName, Example> candidate) {
      CaseKey key = reading.key();
      cases.computeIfPresent(key, (same, found) -> found.counted(reading.readings()));
      if (cases.containsKey(key)) {
         return;
      }
      if (cases.size() >= ObservedCalls.CANDIDATE_LIMIT) {
         leftOut.add();
         return;
      }
      cases.put(key, new ObservedCase(candidate.apply(nextName(key)), CaseTally.first(reading.readings())));
   }

   /**
    * The calls left out because their class came after the most classes a contract
    * keeps (E2.16): the review says so, the cut is never silent.
    */
   public long leftOutCalls() {
      return leftOut.count();
   }

   private ExampleName nextName(CaseKey key) {
      long number = cases.sequencedKeySet().stream().filter(kept -> kept.operation().equals(key.operation())).count()
            + 1;
      return new ExampleName(Technique.TRAFFIC.text() + "-" + number);
   }

   /**
    * The same classes whose masked body values take the value the resolution of
    * PRD §9 gives them, or are noted {@code MaskedValueToComplete} when none does
    * or there is none, the team space having no seed (E2.15).
    */
   public ObservedCases unmasked(Optional<ValueResolution> chain) {
      if (!holdsMaskedValue()) {
         return this;
      }
      SequencedMap<CaseKey, ObservedCase> unmasked = new LinkedHashMap<>();
      cases.forEach((key, found) -> unmasked.put(key, found.unmasked(chain)));
      return new ObservedCases(unmasked, leftOut);
   }

   /** Whether a body value of one of its classes arrived masked (E2.15). */
   public boolean holdsMaskedValue() {
      return stream().anyMatch(ObservedCase::holdsMaskedValue);
   }

   /** One candidate per class, first appeared first. */
   public ExampleSet candidates() {
      return new ExampleSet(stream().map(ObservedCase::candidate).toList());
   }

   public Stream<ObservedCase> stream() {
      return cases.values().stream();
   }
}
