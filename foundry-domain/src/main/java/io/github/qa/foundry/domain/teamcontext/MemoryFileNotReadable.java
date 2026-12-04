package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a file of {@code .foundry/memory/} a generation cannot read (E4.2,
 * PRD §10): one YAML key, the field, holding a list of values, as a YAML
 * dictionary. Names the file.
 */
public final class MemoryFileNotReadable extends RuntimeException {
   private final DictionaryName name;

   public MemoryFileNotReadable(DictionaryName name) {
      super("MemoryFileNotReadable");
      this.name = name;
   }

   /** The file that cannot be read. */
   public DictionaryName name() {
      return name;
   }
}
