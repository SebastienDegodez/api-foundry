package io.github.qa.foundry.domain.design;

import java.util.SequencedMap;

/**
 * One scalar field of an operation's request: a parameter, or a property of an
 * object body; its position in the request and its schema.
 */
public record RequestField(FieldPosition position, SchemaSpec schema) {
   public RequestField(FieldLocation location, FieldPath path, SchemaSpec schema) {
      this(new FieldPosition(location, path), schema);
   }

   public FieldPath path() {
      return position.path();
   }

   boolean isInBody() {
      return position.isInBody();
   }

   /**
    * The traces of an example that sets this field to a designed value: none for
    * the field, whose value no source resolved.
    */
   ValueTraces keptFrom(ValueTraces traces) {
      return traces.without(valuePath());
   }

   /** Where the field sits in an example's request. */
   ValuePath valuePath() {
      return position.valuePath();
   }

   /**
    * Whether the scenario value naming the field, by its own name, is one its
    * schema rejects (E1.3); no value names it, none is rejected.
    */
   boolean rejects(SequencedMap<String, String> cells) {
      return ScenarioCell.named(cells, path().last()).filter(text -> !ScenarioCell.accepted(schema, text)).isPresent();
   }
}
