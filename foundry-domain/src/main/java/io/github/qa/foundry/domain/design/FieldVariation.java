package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * One field a contract declares and the values it took across the calls of a
 * class (E2.14, E2.15).
 */
record FieldVariation(ObservedField field, ObservedSeries series) {
   static FieldVariation of(FieldReading reading) {
      return new FieldVariation(reading.field(), ObservedSeries.of(reading.value().orElseThrow()));
   }

   FieldVariation next(FieldReading reading) {
      return new FieldVariation(field, reading.value().map(series::next).orElse(series));
   }

   /**
    * The Microcks expression of a response field that changed at every call within
    * one form, none for any other field (E2.14).
    */
   Optional<ResolvedValue> expression() {
      return Optional.of(field).filter(ObservedField::isInResponse).flatMap(response -> series.expression())
            .map(expression -> new ResolvedValue(expression, ValueOrigin.microcksExpression()));
   }

   /** Whether it is a body field whose first value the sender masked (E2.15). */
   boolean isMasked() {
      return field.isInBody() && series.isMasked();
   }

   /**
    * The candidate with this masked field set to the value the resolution of PRD
    * §9 gives it, or kept as received and noted {@code MaskedValueToComplete} when
    * no rank gives one: nothing is invented (E2.15).
    */
   Example unmasked(Example candidate, ValueResolution resolution) {
      return resolution.resolve(field.valueField(candidate.operation()))
            .map(resolved -> field.rewritten(candidate, resolved))
            .orElseGet(() -> candidate.noted(new ValueNote(path(), ValueNote.MASKED_VALUE_TO_COMPLETE)));
   }

   /** Whether it sits at that path with that first value. */
   boolean holds(ValuePath path, ExampleValue value) {
      return field.path().equals(path) && series.first().equals(value);
   }

   ValuePath path() {
      return field.path();
   }

   ExampleValue first() {
      return series.first();
   }
}
