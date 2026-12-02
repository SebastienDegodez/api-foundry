package io.github.qa.foundry.domain.design;

/**
 * One scalar field of an operation's request: a parameter, or a property of an
 * object body.
 */
public record RequestField(FieldLocation location, FieldPath path, SchemaSpec schema) {
   boolean isInBody() {
      return location == FieldLocation.BODY;
   }

   /**
    * The traces of an example that sets this field to a designed value: none for
    * the field, whose value no source resolved.
    */
   ValueTraces keptFrom(ValueTraces traces) {
      return traces.without(isInBody() ? path.inRequestBody() : ValuePath.parameter(path.text()));
   }
}
