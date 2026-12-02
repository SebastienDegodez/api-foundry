package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Locale;
import java.util.Optional;

/**
 * What a value source is asked about: the field's operation, its path in the
 * example, its name, its schema, and the value an enclosing declared example
 * gives it (the operation's example, or a member or element of the enclosing
 * object's or array's example). Evolution rule: additions only.
 */
public record ValueField(OperationKey operation, ValuePath path, String name, SchemaSpec schema,
      Optional<ExampleValue> enclosing) {
   /**
    * The field name in lower case, letters and digits only: {@code postal_code} is
    * {@code postalcode}.
    */
   String normalizedName() {
      return normalized(name);
   }

   /** A field name in lower case, letters and digits only. */
   static String normalized(String fieldName) {
      return fieldName.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]", "");
   }

   /** A property of this object field. */
   ValueField property(String property, SchemaSpec propertySchema, Optional<ExampleValue> declared) {
      return new ValueField(operation, path.property(property), property, propertySchema, declared);
   }

   /** An element of this array field, named like the array. */
   ValueField element(int index, SchemaSpec itemSchema, Optional<ExampleValue> declared) {
      return new ValueField(operation, path.element(index), name, itemSchema, declared);
   }
}
