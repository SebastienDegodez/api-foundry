package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.Arrays;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The confidence score of a review item (E4.3, E4.6, PRD §9, H2): the mean
 * weight of the origins of its values and the share of each kind of origin, in
 * the order of {@link OriginKind}. One contract value, three generated values
 * and one AI value score (1.00 + 3 × 0.60 + 0.40) / 5 = 0.64. An item that
 * traces no value has no score. The same values always give the same score: no
 * draw, decimal arithmetic only.
 */
public record ConfidenceScore(List<OriginShare> shares) {
   /** The fixed weights of {@link OriginKind}, versioned with the algorithm. */
   public static final AlgorithmRef WEIGHTS = new AlgorithmRef("confidence.origins", 1);
   private static final int DECIMALS = 2;
   private static final int EXACT = 12;

   public ConfidenceScore {
      shares = List.copyOf(shares);
   }

   /** The score of these values, from their origins. */
   public static ConfidenceScore of(ItemValues traced) {
      return new ConfidenceScore(Arrays.stream(OriginKind.values()).map(kind -> share(kind, traced))
            .filter(share -> share.values() > 0).toList());
   }

   private static OriginShare share(OriginKind kind, ItemValues traced) {
      return new OriginShare(kind,
            (int) traced.values().stream().filter(value -> OriginKind.of(value.origin()) == kind).count());
   }

   /**
    * The score from 0.00 to 1.00, with two decimals rounded down, for display, so
    * that a score shown never reaches a threshold the item is below (a mean of
    * 0.795 shows 0.79); none when the item traces no value.
    */
   public Optional<BigDecimal> score() {
      return Optional.of(values()).filter(count -> count > 0)
            .map(count -> weighed().divide(BigDecimal.valueOf(count), DECIMALS, RoundingMode.DOWN));
   }

   /**
    * Whether one of its values comes from an origin a person must judge (E4.3): an
    * AI, a masked value, an unknown origin.
    */
   public boolean needsAPerson() {
      return shares.stream().anyMatch(share -> share.kind().needsAPerson());
   }

   /**
    * What each share adds to the score, in the order of the shares, with two
    * decimals: each share's weighed values over all the values, rounded by largest
    * remainder so that they add up to the score exactly (0.18, 0.64, 0.14 for a
    * score of 0.96).
    */
   public List<BigDecimal> contributions() {
      List<BigDecimal> exact = shares.stream().map(this::hundredths).toList();
      int missing = score().orElse(BigDecimal.ZERO).movePointRight(DECIMALS).intValueExact()
            - exact.stream().mapToInt(BigDecimal::intValue).sum();
      Set<Integer> raised = IntStream
            .range(0, exact.size()).boxed().sorted(Comparator.comparing((Integer index) -> remainder(exact.get(index)))
                  .reversed().thenComparing(Comparator.naturalOrder()))
            .limit(Math.max(missing, 0)).collect(Collectors.toSet());
      return IntStream.range(0, exact.size())
            .mapToObj(
                  index -> BigDecimal.valueOf(exact.get(index).intValue() + (raised.contains(index) ? 1 : 0), DECIMALS))
            .toList();
   }

   /** What one share adds to the score: its place in {@link #contributions()}. */
   public BigDecimal contribution(OriginShare share) {
      return contributions().get(shares.indexOf(share));
   }

   /**
    * Whether the exact mean weight, before any rounding, is strictly lower than
    * that threshold (E4.3); never for an item without score.
    */
   public boolean isBelow(BigDecimal threshold) {
      return values() > 0 && weighed().compareTo(threshold.multiply(BigDecimal.valueOf(values()))) < 0;
   }

   private BigDecimal hundredths(OriginShare share) {
      return share.weighed().movePointRight(DECIMALS).divide(BigDecimal.valueOf(values()), EXACT, RoundingMode.DOWN);
   }

   private static BigDecimal remainder(BigDecimal hundredths) {
      return hundredths.subtract(hundredths.setScale(0, RoundingMode.DOWN));
   }

   private int values() {
      return shares.stream().mapToInt(OriginShare::values).sum();
   }

   private BigDecimal weighed() {
      return shares.stream().map(OriginShare::weighed).reduce(BigDecimal.ZERO, BigDecimal::add);
   }
}
