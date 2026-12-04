package io.github.qa.foundry.domain.design;

/**
 * In how many of the objects (or calls) that could carry a field it was
 * present: required when in all of them (PRD §8).
 */
public record Presence(int present, int of) {
   public boolean required() {
      return present == of;
   }
}
