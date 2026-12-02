package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Seed;

/**
 * The draws of one field's value: keyed by the team's seed, the algorithm and
 * the field (operation and path), so that the same seed gives the same value
 * and fields do not share their draws (§11 Reproductibilité).
 */
final class FieldDraws {
   private final Seed seed;
   private final DrawSource source;

   FieldDraws(Seed seed, DrawSource source) {
      this.seed = seed;
      this.source = source;
   }

   Draws of(AlgorithmRef algorithm, ValueField field) {
      String subject = String.join("\n", algorithm.text(), field.operation().value(), field.path().text());
      return source.drawsFor(new DrawKey(seed, subject));
   }
}
