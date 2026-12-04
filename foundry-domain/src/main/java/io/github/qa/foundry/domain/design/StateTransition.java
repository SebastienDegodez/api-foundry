package io.github.qa.foundry.domain.design;

/**
 * A transition between two states of a resource (E3.5): {@code PENDING} to
 * {@code PAID}.
 */
public record StateTransition(String from, String to) {
   /** {@code PENDING → PAID}. */
   public String text() {
      return from + " → " + to;
   }
}
