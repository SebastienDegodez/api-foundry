package io.github.qa.foundry.domain.proposal;

import java.math.BigDecimal;

/**
 * How many values of a review item one kind of origin gave (E4.6): one share of
 * its {@link ConfidenceScore}.
 */
public record OriginShare(OriginKind kind, int values) {
   /** The sum of the weights of its values: its count times its kind's weight. */
   BigDecimal weighed() {
      return kind.weight().multiply(BigDecimal.valueOf(values));
   }
}
