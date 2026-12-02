package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What the contract declares about a value field: its name with its schema, and
 * the value an enclosing declared example gives it, if any.
 */
public record FieldDeclaration(NamedSchema named, Optional<ExampleValue> enclosing) {
   String name() {
      return named.name();
   }

   SchemaSpec schema() {
      return named.schema();
   }

   /** The declaration of an element of this array field, named like the array. */
   FieldDeclaration element(SchemaSpec itemSchema, Optional<ExampleValue> declared) {
      return new FieldDeclaration(new NamedSchema(name(), itemSchema), declared);
   }
}
