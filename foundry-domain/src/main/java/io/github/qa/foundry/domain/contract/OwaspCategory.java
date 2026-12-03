package io.github.qa.foundry.domain.contract;

/**
 * The ten categories of the OWASP API Security Top 10 (2023) the security rules
 * are inspired by (E1.18): a finding of a security rule cites its category,
 * written {@code API2:2023}.
 */
public enum OwaspCategory {
   API1, API2, API3, API4, API5, API6, API7, API8, API9, API10;

   private static final String EDITION = ":2023";

   /** The category as the OWASP API Top 10 writes it: {@code API2:2023}. */
   public String identifier() {
      return name() + EDITION;
   }
}
