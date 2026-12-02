package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;
import java.util.Optional;

/**
 * Rank 2 of PRD §9, the Gherkin: the value one row of a scenario's
 * {@code Examples} tables, or a step pattern's parameter, gives the scalar
 * field of the same normalized name, with the origin
 * {@code gherkin <scenario reference>}; the first cell in order when two names
 * normalize alike. Built for one example; an object or an array is composed
 * from its members, never taken from a cell.
 */
final class GherkinValues implements ValueSource {
   private final ValueOrigin origin;
   private final SequencedMap<String, String> values;

   GherkinValues(ScenarioReference scenario, SequencedMap<String, String> values) {
      this.origin = new ValueOrigin(ValueRank.GHERKIN, "gherkin " + scenario.text());
      this.values = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(values));
   }

   @Override
   public ValueRank rank() {
      return ValueRank.GHERKIN;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      SchemaType type = field.schema().type();
      if (type.isObject() || type.isArray()) {
         return Optional.empty();
      }
      return ScenarioCell.named(values, field.name())
            .map(text -> new ResolvedValue(ScenarioCell.json(field.schema(), text), origin));
   }
}
