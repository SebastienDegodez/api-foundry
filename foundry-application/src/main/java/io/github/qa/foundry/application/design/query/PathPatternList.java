package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * Read Model: the path patterns of a team space, in the order the first call of
 * each arrived, at most {@link PathPatterns#SHOWN}, and how many more were not
 * listed; the algorithm that named them; the contract sources that did not
 * answer, so their contracts did not name this time; the team space's path
 * decisions, most recent first (E2.8, E2.12).
 */
public record PathPatternList(AlgorithmRef algorithm, List<ObservedPathPattern> patterns, int hidden,
      List<String> unreached, List<PathPatternDecided> decisions) {
   public PathPatternList {
      patterns = List.copyOf(patterns);
      unreached = List.copyOf(unreached);
      decisions = List.copyOf(decisions);
   }

   /** The pattern written so, among those of the team space now. */
   public Optional<ObservedPathPattern> find(String text) {
      return patterns.stream().filter(observed -> observed.pattern().text().equals(text)).findFirst();
   }
}
