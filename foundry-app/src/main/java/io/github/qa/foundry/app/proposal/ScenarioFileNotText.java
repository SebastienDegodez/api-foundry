package io.github.qa.foundry.app.proposal;

/** Refusal of a feature file that is not UTF-8 text; it names the file. */
public final class ScenarioFileNotText extends RuntimeException {
   private final String path;

   public ScenarioFileNotText(String path) {
      super("ScenarioFileNotText " + path);
      this.path = path;
   }

   public String path() {
      return path;
   }
}
