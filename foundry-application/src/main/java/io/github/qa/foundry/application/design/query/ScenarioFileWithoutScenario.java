package io.github.qa.foundry.application.design.query;

/**
 * Refusal of a feature file that holds no scenario the Gherkin reader can read:
 * a file that is not Gherkin, or a feature without scenario (E1.3). It names
 * the file.
 */
public final class ScenarioFileWithoutScenario extends RuntimeException {
   private final String path;

   public ScenarioFileWithoutScenario(String path) {
      super("ScenarioFileWithoutScenario " + path);
      this.path = path;
   }

   public String path() {
      return path;
   }
}
