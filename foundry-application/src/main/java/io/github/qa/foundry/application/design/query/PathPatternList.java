package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * Read Model: the path patterns of a team space, in the order the first call of
 * each arrived, the algorithm that named them, and the team space's path
 * decisions, most recent first (E2.8, E2.12).
 */
public record PathPatternList(AlgorithmRef algorithm, List<ObservedPathPattern> patterns,
      List<PathPatternDecided> decisions) {
   public PathPatternList {
      patterns = List.copyOf(patterns);
      decisions = List.copyOf(decisions);
   }

   /** The pattern written so, among those of the team space now. */
   public Optional<PathPattern> find(String text) {
      return patterns.stream().map(ObservedPathPattern::pattern).filter(pattern -> pattern.text().equals(text))
            .findFirst();
   }
}
