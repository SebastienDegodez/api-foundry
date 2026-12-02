package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples of a catalogue technique (E1.2, E1.12): for every scalar
 * request field of every operation, one example per value its algorithm
 * designs, the rest of the request nominal. A valid value takes the nominal
 * response, an invalid value the declared validation error response. A field
 * the algorithm finds nothing to vary is not covered; an invalid value without
 * a declared validation error response gives no example and is reported, never
 * invented.
 */
public final class ConstraintExampleDesigner implements ExampleDesigner {
   private final ExampleLabel label;
   private final DesignAlgorithm algorithm;

   public ConstraintExampleDesigner(ExampleLabel label, DesignAlgorithm algorithm) {
      this.label = label;
      this.algorithm = algorithm;
   }

   @Override
   public ExampleDesign design(RestContract contract) {
      return contract.design(this::design);
   }

   private ExampleDesign design(ContractOperation operation) {
      return operation.fields().stream().map(field -> design(operation, field)).reduce(ExampleDesign.none(),
            ExampleDesign::plus);
   }

   private ExampleDesign design(ContractOperation operation, RequestField field) {
      List<DesignedValue> values = algorithm.values(field.schema());
      if (values.isEmpty()) {
         return gap(operation, field, GapReason.NO_CONSTRAINT);
      }
      ExampleDesign examples = new ExampleDesign(
            new ExampleSet(
                  values.stream().flatMap(value -> operation.exampleWith(label, field, value).stream()).toList()),
            List.of());
      boolean invalidWithoutResponse = values.stream().anyMatch(value -> !value.valid())
            && !operation.declaresValidationError();
      return invalidWithoutResponse ? examples.plus(gap(operation, field, GapReason.NO_ERROR_RESPONSE)) : examples;
   }

   private ExampleDesign gap(ContractOperation operation, RequestField field, GapReason reason) {
      return new ExampleDesign(new ExampleSet(List.of()), List.of(operation.gap(label, field, reason)));
   }
}
