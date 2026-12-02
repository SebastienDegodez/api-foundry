package io.github.qa.foundry.domain.design;

/**
 * The technique that produced an example (E1.2): {@code gherkin} for an example
 * a Gherkin scenario produced (E1.3). Later techniques (declared errors,
 * boundaries, partitions) add values.
 */
public enum Technique {
   NOMINAL("nominal"), GHERKIN("gherkin");

   private final String text;

   Technique(String text) {
      this.text = text;
   }

   /** The technique's name, also the name of the example it produces. */
   public String text() {
      return text;
   }
}
