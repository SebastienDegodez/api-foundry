package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.SequencedMap;
import java.util.function.Function;
import java.util.function.Supplier;
import java.util.stream.Stream;

/**
 * The classes of the observed calls of one contract, in the order they first
 * appear (E2.16): at most {@value ObservedCalls#CANDIDATE_LIMIT}, each with its
 * candidate numbered {@code traffic-N} per operation and the calls it stands
 * for.
 */
public final class ObservedCases {
   private final SequencedMap<CaseKey, ObservedCase> cases;
   private final CandidateNumbers numbers;

   ObservedCases() {
      this(new LinkedHashMap<>(), new CandidateNumbers());
   }

   private ObservedCases(SequencedMap<CaseKey, ObservedCase> cases, CandidateNumbers numbers) {
      this.cases = cases;
      this.numbers = numbers;
   }

   /**
    * Counts a call of its class; a new class takes the candidate the call gives
    * under its name, unless the contract already has the most classes it keeps.
    * The class follows the values the call gave its fields (E2.14).
    */
   void count(CaseReading reading, Function<ExampleName, Example> candidate) {
      CaseKey key = reading.key();
      cases.computeIfPresent(key, (same, found) -> found.counted(reading.readings()));
      if (cases.containsKey(key) || cases.size() >= ObservedCalls.CANDIDATE_LIMIT) {
         return;
      }
      cases.put(key,
            new ObservedCase(candidate.apply(numbers.next(key.operation())), CaseTally.first(reading.readings())));
   }

   /**
    * The same classes whose masked body values take the value the resolution of
    * PRD §9 gives them, or are noted {@code MaskedValueToComplete} (E2.15); the
    * resolution is asked for only when some class holds a masked value.
    */
   public ObservedCases unmasked(Supplier<ValueResolution> resolution) {
      if (stream().noneMatch(ObservedCase::holdsMaskedValue)) {
         return this;
      }
      ValueResolution chain = resolution.get();
      SequencedMap<CaseKey, ObservedCase> unmasked = new LinkedHashMap<>();
      cases.forEach((key, found) -> unmasked.put(key, found.unmasked(chain)));
      return new ObservedCases(unmasked, numbers);
   }

   /** One candidate per class, first appeared first. */
   public ExampleSet candidates() {
      return new ExampleSet(stream().map(ObservedCase::candidate).toList());
   }

   public Stream<ObservedCase> stream() {
      return cases.values().stream();
   }
}
