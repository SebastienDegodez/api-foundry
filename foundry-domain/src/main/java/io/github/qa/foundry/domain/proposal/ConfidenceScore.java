package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;

/**
 * The confidence score of a review item (E4.3, E4.6, PRD §9, H2): the mean
 * weight of the origins of its values, with two decimals, rounded half up, and
 * the share of each kind of origin, in the order of {@link OriginKind}. One
 * contract value, three generated values and one AI value score (1.00 + 3 ×
 * 0.60 + 0.40) / 5 = 0.64. An item that traces no value has no score. The same
 * values always give the same score: no draw, decimal arithmetic only.
 */
public record ConfidenceScore(List<OriginShare> shares) {
   /** The fixed weights of {@link OriginKind}, versioned with the algorithm. */
   public static final AlgorithmRef WEIGHTS = new AlgorithmRef("confidence.origins", 1);
   private static final int DECIMALS = 2;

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

   /** The score from 0.00 to 1.00; none when the item traces no value. */
   public Optional<BigDecimal> score() {
      return Optional.of(values()).filter(count -> count > 0).map(count -> ratio(weighed(), count));
   }

   /**
    * What one share adds to the score: its weighed values over all the values,
    * with two decimals ({@code 0.36} for three generated values out of five).
    */
   public BigDecimal contribution(OriginShare share) {
      return ratio(share.weighed(), values());
   }

   /**
    * Whether the score is strictly lower than that threshold (E4.3); never for an
    * item without score.
    */
   public boolean isBelow(BigDecimal threshold) {
      return score().filter(score -> score.compareTo(threshold) < 0).isPresent();
   }

   private int values() {
      return shares.stream().mapToInt(OriginShare::values).sum();
   }

   private BigDecimal weighed() {
      return shares.stream().map(OriginShare::weighed).reduce(BigDecimal.ZERO, BigDecimal::add);
   }

   private static BigDecimal ratio(BigDecimal weighed, int values) {
      return weighed.divide(BigDecimal.valueOf(values), DECIMALS, RoundingMode.HALF_UP);
   }
}
