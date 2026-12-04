package io.github.qa.foundry.application.design.query;

/** Handles {@link ListPathPatterns} through {@link PathPatterns}. */
public final class ListPathPatternsHandler {
   private final PathPatterns patterns;

   public ListPathPatternsHandler(PathPatterns patterns) {
      this.patterns = patterns;
   }

   public PathPatternList handle(ListPathPatterns query) {
      return patterns.of(query.teamSpaceId());
   }
}
