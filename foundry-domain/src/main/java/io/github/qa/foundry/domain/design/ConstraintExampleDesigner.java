package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples of a catalogue technique (E1.2, E1.12): for every scalar
 * request field of every operation, one example per value its algorithm
 * designs, the rest of the request resolved as in the nominal example (PRD §9,
 * E1.8), the designed value traced to the technique. A valid value takes the
 * nominal response, an invalid value the declared validation error response. A
 * field the algorithm finds nothing to vary is not covered; an invalid value
 * without a declared validation error response gives no example, never an
 * invented one, and the field is reported not covered when none of its values
 * gives an example (E1.2).
 */
public record ConstraintExampleDesigner(ExampleLabel label, DesignAlgorithm algorithm) implements ExampleTechnique {
   @Override
   public ExampleDesign design(ContractOperation operation, ValueResolution resolution) {
      return operation.fields().stream().map(field -> design(operation, field, resolution)).reduce(ExampleDesign.none(),
            ExampleDesign::plus);
   }

   private ExampleDesign design(ContractOperation operation, RequestField field, ValueResolution resolution) {
      List<DesignedValue> values = algorithm.values(field.schema());
      if (values.isEmpty()) {
         return gap(operation, field, GapReason.NO_CONSTRAINT);
      }
      ExampleDesign examples = ExampleDesign.of(
            values.stream().flatMap(value -> operation.exampleWith(label, field, value, resolution).stream()).toList());
      boolean uncovered = examples.examples().stream().findAny().isEmpty()
            && values.stream().anyMatch(value -> !value.valid()) && !operation.declaresValidationError();
      return uncovered ? gap(operation, field, GapReason.NO_ERROR_RESPONSE) : examples;
   }

   private ExampleDesign gap(ContractOperation operation, RequestField field, GapReason reason) {
      return new ExampleDesign(new ExampleSet(List.of()), List.of(operation.gap(label, field, reason)), List.of());
   }
}
