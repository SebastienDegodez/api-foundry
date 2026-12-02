package io.github.qa.foundry.domain.teamcontext;

/**
 * The person who ran a first launch, as their identity names them (E5.6, §11
 * Audit). Not blank.
 */
public record SetupAuthor(String name) {
   public SetupAuthor {
      if (name == null || name.isBlank()) {
         throw new IllegalArgumentException("a first launch is run by a named person");
      }
   }
}
