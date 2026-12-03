package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * A person corrects a proposed pattern into another of the same shape: a
 * parameter renamed ({@code /carts/{cartId}} → {@code /carts/{basketId}}) or
 * written as the fixed segment it is ({@code /orders/{orderId}} →
 * {@code /orders/history}); refused with {@link PathCorrectionInvalid}
 * otherwise, or for a generic name (E2.8, E2.12).
 */
public record PathCorrection(PathPattern proposed, PathPattern corrected) implements PathDecision {
   public PathCorrection {
      if (!corrected.corrects(proposed)) {
         throw new PathCorrectionInvalid(proposed.text(), corrected.text());
      }
   }

   /** The corrected pattern, for a path of the proposed pattern that fits it. */
   @Override
   public Optional<DecidedPattern> applyTo(DecidedPattern decided, ObservedPath path) {
      return Optional.of(decided).filter(current -> current.pattern().text().equals(proposed.text()))
            .filter(current -> !corrected.text().equals(proposed.text())).filter(current -> corrected.fits(path))
            .map(current -> new DecidedPattern(corrected, PatternStatus.CORRECTED));
   }

   /**
    * Whether the correction keeps this path fixed: a pattern without parameter,
    * that path.
    */
   @Override
   public boolean keepsFixed(ObservedPath path) {
      return corrected.namedSegments().isEmpty() && corrected.text().equals(path.value());
   }
}
