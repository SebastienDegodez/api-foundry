package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The last rank of PRD §9: the generators answer a field no earlier rank
 * values. The contract and dictionary ranks are proven by
 * value-resolution.feature and dictionaries.feature.
 */
class ValueResolutionTest {
   private static final ValueResolution CONTRACT_AND_GENERATORS = ValueResolution.of(new Seed("4211"),
         ExamplesMode.COMPLETE, ValueLanguage.FR, new SeededDrawSource());

   @Test
   void theGeneratorsAnswerWhenNoEarlierRankDoes() {
      Optional<ValueOrigin> origin = CONTRACT_AND_GENERATORS.resolve(price(null)).map(ResolvedValue::origin);

      assertEquals(Optional.of(new ValueOrigin(ValueRank.GENERATORS, "generators.format v1")), origin);
   }

   private static ValueField price(String example) {
      SchemaSpec schema = new SchemaSpec(
            new DeclaredValues(Optional.ofNullable(example).map(ExampleValue::new), EnumeratedValues.none()),
            new SchemaStructure(SchemaType.of("number"), SchemaMembers.none()));
      return field("price", schema);
   }

   private static ValueField field(String name, SchemaSpec schema) {
      return new ValueField(new OperationKey("GET /pastry/{name}"), ValuePath.responseBody().property(name), name,
            schema, Optional.empty());
   }
}
