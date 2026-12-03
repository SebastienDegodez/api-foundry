package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;
import java.util.stream.Stream;

/**
 * The decisions a team space took on its path patterns, in the order taken
 * (E2.12). A correction applies to every call that follows.
 */
public final class PathDecisions {
   private static final Comparator<DecidedPattern> CORRECTION_FIRST = Comparator
         .comparing((DecidedPattern decided) -> decided.status() != PatternStatus.CORRECTED)
         .thenComparingInt(decided -> decided.pattern().namedCount());

   private final List<PathDecision> decisions;

   public PathDecisions(List<PathDecision> decisions) {
      this.decisions = List.copyOf(decisions);
   }

   /**
    * The pattern of a path once the decisions apply to the pattern
    * {@code path.naming v1} proposed for it: a correction of that pattern whose
    * corrected pattern fits the path, the one with the fewest parameters first,
    * then the latest, applied again to what it gives, as many times as there are
    * decisions at most; else the proposed pattern, confirmed or not.
    */
   public DecidedPattern decide(PathPattern proposed, ObservedPath path) {
      DecidedPattern start = new DecidedPattern(proposed, PatternStatus.PROPOSED);
      return Stream.iterate(start, decided -> next(decided, path)).limit(decisions.size() + 1L)
            .reduce((earlier, later) -> later).orElse(start);
   }

   private DecidedPattern next(DecidedPattern decided, ObservedPath path) {
      return decisions.reversed().stream().flatMap(decision -> decision.applyTo(decided, path).stream())
            .min(CORRECTION_FIRST).orElse(decided);
   }

   /**
    * Whether a person kept this path fixed: it then matches only an operation of
    * that exact path (E2.12).
    */
   public boolean keepsFixed(ObservedPath path) {
      return decisions.stream().anyMatch(decision -> decision.keepsFixed(path));
   }
}
