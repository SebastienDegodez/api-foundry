package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a dictionary edited with a blank line (E5.3): names the dictionary
 * and the line, counted from 1; the entry point picks the message.
 */
public final class DictionaryLineEmpty extends RuntimeException {
   private final transient DictionaryName name;
   private final int line;

   public DictionaryLineEmpty(DictionaryName name, int line) {
      super("DictionaryLineEmpty");
      this.name = name;
      this.line = line;
   }

   public DictionaryName name() {
      return name;
   }

   /** The number of the blank line, from 1. */
   public int line() {
      return line;
   }
}
