package io.github.qa.foundry.domain.design;

/** A constraint of a schema a negative example violates (E1.17). */
public enum Constraint {
   TYPE("type"), FORMAT("format"), PATTERN("pattern"), REQUIRED("required");

   private final String text;

   Constraint(String text) {
      this.text = text;
   }

   public String text() {
      return text;
   }
}
