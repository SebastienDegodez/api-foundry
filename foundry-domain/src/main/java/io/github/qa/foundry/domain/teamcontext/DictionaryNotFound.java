package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of an edit of a dictionary the team space does not have (E5.3, §11
 * Isolation): the same for a dictionary of another team space, or a name that
 * names no file; names the dictionary as it was asked for, the entry point
 * picks the message.
 */
public final class DictionaryNotFound extends RuntimeException {
   private final String name;

   public DictionaryNotFound(String name) {
      super("DictionaryNotFound");
      this.name = name;
   }

   /** The name asked for. */
   public String name() {
      return name;
   }
}
