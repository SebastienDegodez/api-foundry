package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * A decided pattern and the observed paths it holds, in arrival order (E2.8,
 * E2.12).
 */
public record PathPatternGroup(DecidedPattern decided, ObservedPaths paths) {
   /** How many calls it holds. */
   public int calls() {
      return paths.count();
   }

   /** The first distinct paths it holds, at most that many. */
   public List<String> observed(int limit) {
      return paths.stream().map(ObservedPath::value).distinct().limit(limit).toList();
   }
}
