package io.github.qa.foundry.domain.design;

/**
 * A value an algorithm designs for a field: the case that names its example,
 * and the value as JSON text in its partition, valid or invalid.
 */
public record DesignedValue(String caseName, PartitionedValue partitioned) {
   public DesignedValue(String caseName, ExampleValue value, boolean valid) {
      this(caseName, new PartitionedValue(value, valid));
   }

   /** A value named after itself: a string without its quotes. */
   static DesignedValue of(ExampleValue value, boolean valid) {
      return new DesignedValue(value.text(), value, valid);
   }

   public ExampleValue value() {
      return partitioned.value();
   }

   /** The value as the technique of {@code label} sets it, traced to it (E1.8). */
   ResolvedValue setBy(ExampleLabel label) {
      return new ResolvedValue(value(), ValueOrigin.setBy(label));
   }

   public boolean valid() {
      return partitioned.valid();
   }
}
