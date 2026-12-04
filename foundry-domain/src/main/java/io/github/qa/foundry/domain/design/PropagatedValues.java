package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The values a step of an existing Arazzo sets on its example (E3.8): the
 * identifiers the earlier steps propagate and the values its criteria ask, each
 * on the scalar field of the same normalized name, written against the field's
 * schema, at the rank of a technique, origin {@code arazzo <expression>}. Built
 * for one example; an object or an array is composed from its members.
 */
final class PropagatedValues implements ValueSource {
   private static final String ORIGIN = "arazzo ";

   private final SequencedMap<String, PropagatedSource> sources;

   PropagatedValues(SequencedMap<String, PropagatedSource> sources) {
      this.sources = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(sources));
   }

   @Override
   public ValueRank rank() {
      return ValueRank.TECHNIQUE;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      SchemaType type = field.schema().type();
      if (type.isObject() || type.isArray()) {
         return Optional.empty();
      }
      String normalized = ValueField.normalized(field.name());
      return sources.entrySet().stream().filter(source -> ValueField.normalized(source.getKey()).equals(normalized))
            .findFirst().map(Map.Entry::getValue)
            .map(source -> new ResolvedValue(ScenarioCell.json(field.schema(), source.value()),
                  new ValueOrigin(ValueRank.TECHNIQUE, ORIGIN + source.expression())));
   }
}
