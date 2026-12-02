package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.math.BigInteger;
import java.math.RoundingMode;
import java.util.Optional;
import java.util.Random;

/**
 * A number or an integer that respects every declared constraint (PRD §9): its
 * minimum and maximum, exclusive or not, and its {@code multipleOf}; a number
 * without step has two decimals. A side without bound spans one hundred steps
 * from the other, or from 1 when neither is declared.
 */
final class NumberValues {
   private static final String INTEGER = "integer";
   private static final String NUMBER = "number";
   private static final BigDecimal CENT = new BigDecimal("0.01");
   private static final BigInteger SPAN = BigInteger.valueOf(99);

   private NumberValues() {
   }

   /**
    * A value within the range as JSON; none for another type, an empty range or a
    * step that is not positive.
    */
   static Optional<String> within(SchemaSpec schema, Random random) {
      SchemaType type = schema.type();
      NumericRange range = schema.range();
      boolean integer = INTEGER.equals(type.name());
      if (!integer && !NUMBER.equals(type.name())) {
         return Optional.empty();
      }
      BigDecimal step = range.multipleOf().orElse(integer ? BigDecimal.ONE : CENT);
      if (step.signum() <= 0 || integer && step.stripTrailingZeros().scale() > 0) {
         return Optional.empty();
      }
      Optional<BigInteger> lowest = range.minimum().map(bound -> lowest(bound, step));
      Optional<BigInteger> highest = range.maximum().map(bound -> highest(bound, step));
      BigInteger low = lowest.orElseGet(() -> highest.map(high -> high.subtract(SPAN))
            .orElse(BigDecimal.ONE.divide(step, 0, RoundingMode.CEILING).toBigInteger()));
      BigInteger high = highest.orElse(low.add(SPAN));
      if (low.compareTo(high) > 0) {
         return Optional.empty();
      }
      BigInteger count = high.subtract(low).add(BigInteger.ONE);
      BigInteger multiple = low.add(BigInteger.valueOf(random.nextLong()).mod(count));
      BigDecimal value = step.multiply(new BigDecimal(multiple));
      return Optional.of(integer
            ? value.toBigInteger().toString()
            : value.setScale(Math.max(step.scale(), 0), RoundingMode.UNNECESSARY).toPlainString());
   }

   /** The smallest multiple of the step the minimum allows. */
   private static BigInteger lowest(NumericBound minimum, BigDecimal step) {
      BigDecimal[] division = minimum.value().divideAndRemainder(step);
      BigInteger multiple = minimum.value().divide(step, 0, RoundingMode.CEILING).toBigInteger();
      boolean onTheBound = division[1].signum() == 0;
      return minimum.exclusive() && onTheBound ? multiple.add(BigInteger.ONE) : multiple;
   }

   /** The largest multiple of the step the maximum allows. */
   private static BigInteger highest(NumericBound maximum, BigDecimal step) {
      BigDecimal[] division = maximum.value().divideAndRemainder(step);
      BigInteger multiple = maximum.value().divide(step, 0, RoundingMode.FLOOR).toBigInteger();
      boolean onTheBound = division[1].signum() == 0;
      return maximum.exclusive() && onTheBound ? multiple.subtract(BigInteger.ONE) : multiple;
   }
}
