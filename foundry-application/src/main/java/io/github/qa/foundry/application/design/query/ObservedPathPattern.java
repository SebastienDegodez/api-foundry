package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PatternStatus;
import java.util.List;

/**
 * One pattern of a team space's traffic: the pattern with its parameters and
 * their origins, its status, how many calls it holds and the first paths it
 * holds, at most three (E2.8, E2.12).
 */
public record ObservedPathPattern(PathPattern pattern, PatternStatus status, int calls, List<String> observed) {
   public ObservedPathPattern {
      observed = List.copyOf(observed);
   }
}
