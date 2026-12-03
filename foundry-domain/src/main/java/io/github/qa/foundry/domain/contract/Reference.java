package io.github.qa.foundry.domain.contract;

/**
 * A {@code $ref} as written ({@code #/components/schemas/Adress}) and where it
 * is written (E1.9).
 */
public record Reference(String target, Location location) {
   private static final String LOCAL = "#/";

   /** A reference inside the same document, which its JSON pointer resolves. */
   public boolean local() {
      return target.startsWith(LOCAL);
   }
}
