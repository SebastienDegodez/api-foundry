package io.github.qa.foundry.domain.traffic;

/**
 * A number of spans: those of one export, or those a queue holds (E2.1, §11
 * Scalabilité).
 */
public record SpanCount(int value) {
   public static SpanCount none() {
      return new SpanCount(0);
   }

   public SpanCount plus(SpanCount more) {
      return new SpanCount(value + more.value);
   }

   public SpanCount minus(SpanCount fewer) {
      return new SpanCount(value - fewer.value);
   }

   /** Half of these spans, rounded down. */
   public SpanCount half() {
      return new SpanCount(value / 2);
   }

   public boolean isNone() {
      return value == 0;
   }

   /**
    * Whether the spans arriving still fit under the bound with these: always when
    * these are none, so that what arrives is never refused for its size alone.
    */
   public boolean takes(SpanCount arriving, SpanCount bound) {
      return isNone() || (long) value + arriving.value <= bound.value;
   }
}
