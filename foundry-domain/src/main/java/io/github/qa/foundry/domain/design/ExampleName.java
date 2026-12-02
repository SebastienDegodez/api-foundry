package io.github.qa.foundry.domain.design;

/**
 * The name of an example within its operation, prefixed by what produced it:
 * {@code nominal}, {@code declared-error-404},
 * {@code negative-format-customer.email}, or {@code <algorithm> <field> <case>}
 * such as {@code boundary.values price 0.00}; it also carries the technique in
 * the APIExamples file.
 */
public record ExampleName(String value) {
   static ExampleName of(ExampleLabel label) {
      return new ExampleName(label.prefix());
   }

   /** The label's prefix and a suffix: {@code declared-error-404}. */
   static ExampleName of(ExampleLabel label, String suffix) {
      return new ExampleName(label.prefix() + "-" + suffix);
   }

   static ExampleName of(ExampleLabel label, FieldPath field, String caseName) {
      return new ExampleName(label.prefix() + " " + field.text() + " " + caseName);
   }
}
