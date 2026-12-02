package io.github.qa.foundry.domain.design;

/**
 * One scalar field of an operation's request: a parameter, or a property of an
 * object body.
 */
public record RequestField(FieldLocation location, FieldPath path, SchemaSpec schema) {
   boolean isInBody() {
      return location == FieldLocation.BODY;
   }
}
