package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;

/**
 * Rank 2 of PRD §9, the Gherkin: the value one row of a scenario's
 * {@code Examples} tables, or a step pattern's parameter, gives the scalar
 * field of the same normalized name, with the origin
 * {@code gherkin <scenario reference>}. Built for one example; an object or an
 * array is composed from its members, never taken from a cell.
 */
final class GherkinValues implements ValueSource {
   private final ValueOrigin origin;
   private final Map<String, String> values;

   GherkinValues(ScenarioReference scenario, Map<String, String> values) {
      this.origin = new ValueOrigin(ValueRank.GHERKIN, "gherkin " + scenario.text());
      this.values = Map.copyOf(values);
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
      return values.entrySet().stream()
            .filter(entry -> ValueField.normalized(entry.getKey()).equals(field.normalizedName())).findFirst()
            .map(entry -> new ResolvedValue(ScenarioCell.json(field.schema(), entry.getValue()), origin));
   }
}
