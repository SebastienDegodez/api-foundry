package io.github.qa.foundry.domain.design;

/** The shape of a schema: its type and its members. */
public record SchemaStructure(SchemaType type, SchemaMembers members) {
   /**
    * An object, or an array whose items have a schema: a value made of its
    * members' values.
    */
   boolean isComposite() {
      return type.isObject() || type.isArray() && members.items().isPresent();
   }
}
