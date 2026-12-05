package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The decisions a team space took on its path patterns, in the order taken
 * (E2.12). A correction applies to every call that follows.
 */
public final class PathDecisions {
   private final List<PathDecision> decisions;

   public PathDecisions(List<PathDecision> decisions) {
      this.decisions = List.copyOf(decisions);
   }

   /**
    * The pattern of a path once the decisions apply to the pattern
    * {@code path.naming v2} proposed for it, one after the other in the order they
    * were taken, each to what the earlier ones gave: a confirmation of that
    * pattern confirms it, a correction of that pattern whose corrected pattern
    * fits the path replaces it. The latest decision holds, so a rename reverted
    * stays reverted; one pass over the decisions.
    */
   public DecidedPattern decide(PathPattern proposed, ObservedPath path) {
      DecidedPattern decided = new DecidedPattern(proposed, PatternStatus.PROPOSED);
      for (PathDecision decision : decisions) {
         decided = decision.applyTo(decided, path).orElse(decided);
      }
      return decided;
   }

   /**
    * Whether a person kept this path fixed: it then matches only an operation of
    * that exact path (E2.12).
    */
   public boolean keepsFixed(ObservedPath path) {
      return decisions.stream().anyMatch(decision -> decision.keepsFixed(path));
   }
}
