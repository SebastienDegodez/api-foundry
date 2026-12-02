package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a team dictionary that names no field, holds no value or has
 * another shape than one CSV column or one YAML key holding a list (E1.1):
 * names the file; the entry point picks the message.
 */
public final class DictionaryNotReadable extends RuntimeException {
   private final transient DictionaryName name;

   public DictionaryNotReadable(DictionaryName name) {
      super("DictionaryNotReadable");
      this.name = name;
   }

   public DictionaryName name() {
      return name;
   }
}
