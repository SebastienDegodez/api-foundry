package io.github.qa.foundry.application.design.command;

/**
 * Refusal of a decision on a pattern that is not one of the team space's path
 * patterns now (E2.12). Names the pattern.
 */
public final class PathPatternNotFound extends RuntimeException {
   private final String pattern;

   public PathPatternNotFound(String pattern) {
      super("PathPatternNotFound");
      this.pattern = pattern;
   }

   public String pattern() {
      return pattern;
   }
}
