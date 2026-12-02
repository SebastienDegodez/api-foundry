package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The order of PRD §9 with a stand-in rank-3 source, written by story #16
 * before the dictionaries existed: branch_unreachable_via_AC of its test plan.
 * The dictionary value 9.90 is the one its AC-01 names; since story #55 the
 * real rank 3 ({@link TeamDictionaries}) is proven by value-resolution.feature
 * S1 and dictionaries.feature.
 */
class ValueResolutionTest {
   private static final ValueResolution CONTRACT_AND_GENERATORS = ValueResolution.of(new Seed("4211"),
         ExamplesMode.COMPLETE, ValueLanguage.FR, new SeededDrawSource());
   private static final ValueOrigin DICTIONARY = new ValueOrigin(ValueRank.DICTIONARY, "dictionary prices.csv");

   @Test
   void theContractWinsOverADictionary() {
      ValueResolution resolution = CONTRACT_AND_GENERATORS.with(dictionary("9.90"));

      Optional<ResolvedValue> price = resolution.resolve(price("4.4"));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("4.4"), ValueOrigin.contract())), price);
   }

   @Test
   void aDictionaryWinsOverTheGenerators() {
      ValueResolution resolution = CONTRACT_AND_GENERATORS.with(dictionary("9.90"));

      Optional<ResolvedValue> price = resolution.resolve(price(null));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("9.90"), DICTIONARY)), price);
   }

   @Test
   void theGeneratorsAnswerWhenNoEarlierRankDoes() {
      Optional<ValueOrigin> origin = CONTRACT_AND_GENERATORS.resolve(price(null)).map(ResolvedValue::origin);

      assertEquals(Optional.of(new ValueOrigin(ValueRank.GENERATORS, "generators.format v1")), origin);
   }

   @Test
   void aFieldNoRankRecognisesHasNoValue() {
      SchemaSpec unknown = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("boolean"), SchemaMembers.none()));

      assertEquals(Optional.empty(), CONTRACT_AND_GENERATORS.resolve(field("active", unknown)));
   }

   private static ValueSource dictionary(String value) {
      return new ValueSource() {
         @Override
         public ValueRank rank() {
            return ValueRank.DICTIONARY;
         }

         @Override
         public Optional<ResolvedValue> valueOf(ValueField field) {
            return Optional.of(new ResolvedValue(new ExampleValue(value), DICTIONARY));
         }
      };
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
