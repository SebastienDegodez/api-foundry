package io.github.qa.foundry.application.design.query;

/**
 * Refusal of a feature file longer than the bound allows, left unread; it names
 * the file.
 */
public final class ScenarioFileTooLong extends RuntimeException {
   private final String path;
   private final int longest;

   public ScenarioFileTooLong(String path, int longest) {
      super("ScenarioFileTooLong " + path);
      this.path = path;
      this.longest = longest;
   }

   public String path() {
      return path;
   }

   public int longest() {
      return longest;
   }
}
