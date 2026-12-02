package io.github.qa.foundry.domain.design;

/**
 * The name of an example within its operation: {@code nominal}, or
 * {@code <algorithm> <field> <case>} such as
 * {@code boundary.values price 0.00}; it also carries the technique in the
 * APIExamples file.
 */
public record ExampleName(String value) {
   static ExampleName of(ExampleLabel label) {
      return new ExampleName(label.prefix());
   }

   static ExampleName of(ExampleLabel label, FieldPath field, String caseName) {
      return new ExampleName(label.prefix() + " " + field.text() + " " + caseName);
   }
}
