package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of an edit of a dictionary the team space does not have (E5.3, §11
 * Isolation): the same for a dictionary of another team space; names the
 * dictionary, the entry point picks the message.
 */
public final class DictionaryNotFound extends RuntimeException {
   private final transient DictionaryName name;

   public DictionaryNotFound(DictionaryName name) {
      super("DictionaryNotFound");
      this.name = name;
   }

   public DictionaryName name() {
      return name;
   }
}
