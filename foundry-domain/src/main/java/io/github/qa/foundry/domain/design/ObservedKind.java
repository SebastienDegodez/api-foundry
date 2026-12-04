package io.github.qa.foundry.domain.design;

/**
 * What one value observed in a body is, as {@code schema.inference v1} reads it
 * (PRD §8): a JSON type, written as JSON Schema writes it, or a string its
 * sender masked (E2.15), which proves a presence, never a type.
 */
public enum ObservedKind {
   OBJECT("object"), ARRAY("array"), STRING("string"), INTEGER("integer"), NUMBER("number"), BOOLEAN("boolean"), NULL(
         "null"), MASKED("masked");

   private final String type;

   ObservedKind(String type) {
      this.type = type;
   }

   /** The type as JSON Schema writes it: {@code integer}. */
   public String type() {
      return type;
   }

   /** Whether it tells a type: every kind but a masked value. */
   boolean typed() {
      return this != MASKED;
   }

   /**
    * Whether it is a type two of which conflict: neither {@code null} nor a masked
    * value.
    */
   boolean definite() {
      return typed() && this != NULL;
   }
}
