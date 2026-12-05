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
      return Optional.of(field).filter(ObservedField::isInResponse)
            .flatMap(response -> series.expression(response.schema()))
            .map(expression -> new ResolvedValue(expression, ValueOrigin.microcksExpression()));
   }

   /**
    * Whether it is a body field whose first value the sender masked, a value its
    * schema does not enumerate (E2.15).
    */
   boolean isMasked() {
      return field.isInBody() && holdsMaskedValue();
   }

   /**
    * Whether its first value is one the sender masked, a value its schema does not
    * enumerate, whatever the field: a body field, a path or a query parameter
    * (E2.15).
    */
   private boolean holdsMaskedValue() {
      return series.isMasked() && !field.schema().enumeration().contains(first());
   }

   /** Whether it is a field of the request, a parameter or a body field. */
   boolean isInRequest() {
      return !field.isInResponse();
   }

   /**
    * Whether it is a body field whose observed text holds {@code {{}, which
    * Microcks would read as a template of its own.
    */
   boolean holdsTemplate() {
      return field.isInBody() && series.holdsTemplate();
   }

   /** The candidate with this field noted {@code ObservedTemplate}. */
   Example templateNoted(Example candidate) {
      return candidate.noted(new ValueNote(path(), ValueNote.OBSERVED_TEMPLATE));
   }

   /**
    * The candidate with this masked field set to the value the resolution of PRD
    * §9 gives it, or kept as received and noted {@code MaskedValueToComplete} when
    * no rank gives one or there is no resolution: nothing is invented (E2.15).
    */
   Example unmasked(Example candidate, Optional<ResolvedValue> resolved) {
      return resolved.map(value -> field.rewritten(candidate, value))
            .orElseGet(() -> candidate.noted(new ValueNote(path(), ValueNote.MASKED_VALUE_TO_COMPLETE)));
   }

   /** The value the resolution of PRD §9 gives this field, if a rank gives one. */
   Optional<ResolvedValue> resolved(Example candidate, Optional<ValueResolution> resolution) {
      return resolution.flatMap(chain -> chain.resolve(field.valueField(candidate.operation())));
   }

   /**
    * Where it sits in a body, the same in the request and in the response
    * ({@code customer.email}): the key of the value drawn once for it.
    */
   FieldPath place() {
      return field.field().path();
   }

   ValuePath path() {
      return field.path();
   }

   /**
    * The candidate with the value it copied from the first call for this field
    * traced to {@code traffic}, or to {@code traffic masked} when the sender
    * masked it, a parameter as a body field, and no rank replaced it; a field the
    * candidate traces already keeps its origin (E2.3, E2.15).
    */
   Example observed(Example candidate) {
      return candidate.tracedAs(path(), first(), holdsMaskedValue() ? ValueOrigin.masked() : ValueOrigin.observed());
   }

   ExampleValue first() {
      return series.first();
   }
}
