package io.github.qa.foundry.domain.contract;

/**
 * A versioned audit rule or ruleset, written {@code audit.references v1}
 * (E1.9): an identifier and a version from 1. A rule that changes its findings
 * takes a new version.
 */
public record RuleIdentity(String id, int version) {
   public RuleIdentity {
      if (id.isBlank()) {
         throw new IllegalArgumentException("A rule needs an identifier");
      }
      if (version < 1) {
         throw new IllegalArgumentException("A rule version starts at 1: " + version);
      }
   }

   /** The identity as a finding cites it: {@code audit.references v1}. */
   public String text() {
      return id + " v" + version;
   }
}
