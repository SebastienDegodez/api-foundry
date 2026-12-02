package io.github.qa.foundry.domain.design;

/**
 * The technique that produced an example (E1.2). Later techniques (declared
 * errors, boundaries, partitions) add values.
 */
public enum Technique {
   NOMINAL("nominal");

   private final String text;

   Technique(String text) {
      this.text = text;
   }

   /** The technique's name, also the name of the example it produces. */
   public String text() {
      return text;
   }
}
