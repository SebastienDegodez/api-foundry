package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.IntStream;

/**
 * How each field its contract declares varied across the calls of one class,
 * the fields the class carries, in contract order (E2.14, E2.15). Every call of
 * a class carries the same fields, a field's absence being part of its class
 * (E2.16), so the fields of a later call follow those of the first one by one.
 */
final class FieldVariations {
   private final List<FieldVariation> variations;

   private FieldVariations(List<FieldVariation> variations) {
      this.variations = List.copyOf(variations);
   }

   /** The fields of the first call of a class. */
   static FieldVariations of(FieldReadings first) {
      return new FieldVariations(first.present().map(FieldVariation::of).toList());
   }

   /** The same fields once a later call of the class gave them these values. */
   FieldVariations next(FieldReadings call) {
      List<FieldReading> readings = call.present().toList();
      return new FieldVariations(IntStream.range(0, Math.min(variations.size(), readings.size()))
            .mapToObj(index -> variations.get(index).next(readings.get(index))).toList());
   }

   /**
    * The candidate with each response field that changed at every call within one
    * form written as its Microcks expression, unless it repeats what the
    * candidate's request sent (E2.14).
    */
   Example stabilized(Example candidate) {
      return variations.stream().filter(this::changesOnItsOwn).reduce(candidate,
            (example, variation) -> variation.field().rewritten(example, variation.expression().orElseThrow()),
            (kept, unused) -> kept);
   }

   /** Whether one of its body fields arrived masked (E2.15). */
   boolean holdsMaskedValue() {
      return variations.stream().anyMatch(FieldVariation::isMasked);
   }

   /**
    * The candidate with each masked body field set to the value the resolution of
    * PRD §9 gives it, or noted {@code MaskedValueToComplete} when none does
    * (E2.15).
    */
   Example unmasked(Example candidate, ValueResolution resolution) {
      return variations.stream().filter(FieldVariation::isMasked).reduce(candidate,
            (example, variation) -> variation.unmasked(example, resolution), (kept, unused) -> kept);
   }

   private boolean changesOnItsOwn(FieldVariation variation) {
      return variation.expression().isPresent() && variation.path().requestCounterparts().stream()
            .noneMatch(request -> variations.stream().anyMatch(other -> other.holds(request, variation.first())));
   }
}
