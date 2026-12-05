package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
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
    * form written as its Microcks expression, unless its value is one the
    * candidate's request sent, in a parameter or a body field at any depth
    * (E2.14); each body field whose observed text holds {@code {{} noted
    * {@code ObservedTemplate}, kept as observed, so that a reviewer tells it from
    * an expression Foundry wrote.
    */
   Example stabilized(Example candidate) {
      Example stable = variations.stream().filter(this::changesOnItsOwn).reduce(candidate,
            (example, variation) -> variation.field().rewritten(example, variation.expression().orElseThrow()),
            (kept, unused) -> kept);
      Example declared = variations.stream().filter(FieldVariation::holdsTemplate).reduce(stable,
            (example, variation) -> variation.templateNoted(example), (kept, unused) -> kept);
      return undeclaredTemplates(declared);
   }

   /**
    * The candidate with each member of its response body that holds {@code {{}
    * and no declared field reads noted {@code ObservedTemplate} too: Microcks
    * would read it as a template all the same.
    */
   private Example undeclaredTemplates(Example candidate) {
      List<ValuePath> declared = variations.stream().map(FieldVariation::path).toList();
      return candidate.response().payload().flatMap(Payload::body).stream()
            .flatMap(body -> TemplateMembers.of(body, ValuePath.responseBody()))
            .filter(path -> !declared.contains(path)).reduce(candidate,
                  (example, path) -> example.noted(new ValueNote(path, ValueNote.OBSERVED_TEMPLATE)),
                  (kept, unused) -> kept);
   }

   /**
    * The candidate with each field the calls gave and nothing else traced traced
    * to the observed call it was copied from (E2.3, E2.15), so that its confidence
    * score weighs every value it holds (E4.6).
    */
   Example observed(Example candidate) {
      return variations.stream().reduce(candidate, (example, variation) -> variation.observed(example),
            (kept, unused) -> kept);
   }

   /** Whether one of its body fields arrived masked (E2.15). */
   boolean holdsMaskedValue() {
      return variations.stream().anyMatch(FieldVariation::isMasked);
   }

   /**
    * The candidate with each masked body field set to the value the resolution of
    * PRD §9 gives it, or noted {@code MaskedValueToComplete} when none does, or
    * when there is no resolution, the team space having no seed (E2.15). Masked
    * fields of the same name take the same value, drawn once: a response that
    * sends back the masked {@code email} its request carried still sends back the
    * request's.
    */
   Example unmasked(Example candidate, Optional<ValueResolution> resolution) {
      Map<FieldPath, Optional<ResolvedValue>> drawn = new HashMap<>();
      return variations.stream().filter(FieldVariation::isMasked).reduce(candidate,
            (example, variation) -> variation.unmasked(example,
                  drawn.computeIfAbsent(variation.place(), place -> variation.resolved(example, resolution))),
            (kept, unused) -> kept);
   }

   private boolean changesOnItsOwn(FieldVariation variation) {
      return variation.expression().isPresent()
            && variations.stream().noneMatch(other -> other.isInRequest() && other.first().equals(variation.first()));
   }
}
