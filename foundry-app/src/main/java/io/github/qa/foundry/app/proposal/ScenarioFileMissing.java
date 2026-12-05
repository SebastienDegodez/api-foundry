package io.github.qa.foundry.app.proposal;

/**
 * Refusal of a check that carries no feature file in its multipart field
 * {@code feature}: a bad request, never a server error.
 */
public final class ScenarioFileMissing extends RuntimeException {
   public ScenarioFileMissing() {
      super("ScenarioFileMissing");
   }
}
