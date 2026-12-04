package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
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
   private final SequencedMap<CaseKey, ObservedCase> cases = new LinkedHashMap<>();
   private final CandidateNumbers numbers = new CandidateNumbers();

   /**
    * Counts a call of that class; a new class takes the candidate the call gives
    * under its name, unless the contract already has the most classes it keeps.
    */
   void count(CaseKey key, Function<ExampleName, Example> candidate) {
      cases.computeIfPresent(key, (same, found) -> found.counted());
      if (cases.containsKey(key) || cases.size() >= ObservedCalls.CANDIDATE_LIMIT) {
         return;
      }
      cases.put(key, new ObservedCase(candidate.apply(numbers.next(key.operation())), CallCount.one()));
   }

   /** One candidate per class, first appeared first. */
   public ExampleSet candidates() {
      return new ExampleSet(stream().map(ObservedCase::candidate).toList());
   }

   public Stream<ObservedCase> stream() {
      return cases.values().stream();
   }
}
