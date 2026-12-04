package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** A person confirms a proposed pattern as it is (E2.12). */
public record PathConfirmation(PathPattern pattern) implements PathDecision {
   @Override
   public Optional<DecidedPattern> applyTo(DecidedPattern decided, ObservedPath path) {
      return Optional.of(decided).filter(proposed -> proposed.status() == PatternStatus.PROPOSED)
            .filter(proposed -> proposed.pattern().text().equals(pattern.text()))
            .map(proposed -> new DecidedPattern(proposed.pattern(), PatternStatus.CONFIRMED));
   }

   @Override
   public boolean keepsFixed(ObservedPath path) {
      return false;
   }
}
