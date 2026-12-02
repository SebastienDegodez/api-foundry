package io.github.qa.foundry.domain.design;

/**
 * A value an algorithm designs for a field: the case that names its example,
 * the value as JSON text, valid or invalid.
 */
public record DesignedValue(String caseName, ExampleValue value, boolean valid) {
   /** A value named after itself: a string without its quotes. */
   static DesignedValue of(ExampleValue value, boolean valid) {
      return new DesignedValue(value.text(), value, valid);
   }
}
