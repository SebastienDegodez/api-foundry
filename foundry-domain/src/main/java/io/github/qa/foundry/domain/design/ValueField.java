package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Locale;
import java.util.Optional;

/**
 * What a value source is asked about: the field's address, its operation and
 * its path in the example, and its declaration, its name, its schema and the
 * value an enclosing declared example gives it (the operation's example, or a
 * member or element of the enclosing object's or array's example). Evolution
 * rule: additions only.
 */
public record ValueField(FieldAddress address, FieldDeclaration declaration) {
   public ValueField(OperationKey operation, ValuePath path, String name, SchemaSpec schema,
         Optional<ExampleValue> enclosing) {
      this(new FieldAddress(operation, path), new FieldDeclaration(new NamedSchema(name, schema), enclosing));
   }

   public OperationKey operation() {
      return address.operation();
   }

   public ValuePath path() {
      return address.path();
   }

   public String name() {
      return declaration.name();
   }

   public SchemaSpec schema() {
      return declaration.schema();
   }

   /** The value an enclosing declared example gives the field, if any. */
   public Optional<ExampleValue> enclosing() {
      return declaration.enclosing();
   }

   /**
    * The field name in lower case, letters and digits only: {@code postal_code} is
    * {@code postalcode}.
    */
   String normalizedName() {
      return normalized(name());
   }

   /** A name in lower case, letters and digits only. */
   static String normalized(String name) {
      return name.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]", "");
   }

   /**
    * Whether it is a parameter its operation's path names, the key Microcks
    * dispatches on: {@code name} of {@code GET /pastry/{name}} (PRD §5).
    */
   boolean isPathParameter() {
      return path().isParameter() && operation().value().contains("{" + name() + "}");
   }

   /** A property of this object field. */
   ValueField property(String property, SchemaSpec propertySchema, Optional<ExampleValue> declared) {
      return new ValueField(address.property(property),
            new FieldDeclaration(new NamedSchema(property, propertySchema), declared));
   }

   /** An element of this array field, named like the array. */
   ValueField element(int index, SchemaSpec itemSchema, Optional<ExampleValue> declared) {
      return new ValueField(address.element(index), declaration.element(itemSchema, declared));
   }
}
