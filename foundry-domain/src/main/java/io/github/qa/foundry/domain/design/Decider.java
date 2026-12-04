package io.github.qa.foundry.domain.design;

/**
 * The person who decided on a path pattern, as the entry point knows them (the
 * OIDC user); not blank (E2.12, §11 Audit).
 */
public record Decider(String name) {
   public Decider {
      if (name.isBlank()) {
         throw new IllegalArgumentException("A path decision needs its decider");
      }
   }
}
