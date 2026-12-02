package io.github.qa.foundry.domain.design;

/**
 * One resolved value of an example and where it came from (E1.8): its path in
 * the example, and the value with its origin.
 */
public record ValueTrace(ValuePath path, ResolvedValue resolved) {
   public ValueTrace(ValuePath path, ExampleValue value, ValueOrigin origin) {
      this(path, new ResolvedValue(value, origin));
   }

   public ExampleValue value() {
      return resolved.value();
   }

   public ValueOrigin origin() {
      return resolved.origin();
   }
}
