package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * Rank 3 of PRD §9 (story #55): the typing of a dictionary's text values by the
 * field's schema type, the name match, the order of the dictionaries, the
 * seeded draw and the unused dictionaries of a contract — combinatorial_economy
 * and branch_unreachable_via_AC rows of the test plan.
 */
class TeamDictionariesTest {
   private static final Seed SEED = new Seed("4211");
   private static final OperationKey READ = new OperationKey("GET /pastry/{name}");

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"string|Paris-Brest|\"Paris-Brest\"", "|9.90|\"9.90\"", "number|9.90|9.90",
         "number|-1.5e3|-1.5e3", "integer|42|42", "boolean|true|true", "boolean|false|false"})
   void aValueOfTheFieldsTypeIsWrittenAsJson(String type, String text, String json) {
      Optional<ResolvedValue> value = dictionaries(new ValueDictionary("d.csv", "field", List.of(text)))
            .valueOf(field("field", scalar(type)));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue(json), ValueOrigin.dictionary("d.csv"))), value);
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"number|9,90", "number|09.9", "number|1.", "integer|4.2", "integer|01",
         "boolean|yes", "object|{}", "array|[]"})
   void aTextThatIsNoValueOfTheFieldsTypeGivesNoValue(String type, String text) {
      assertEquals(Optional.empty(),
            dictionaries(new ValueDictionary("d.csv", "field", List.of(text))).valueOf(field("field", scalar(type))));
   }

   @Test
   void onlyTheValuesOfTheFieldsTypeAreDrawn() {
      ValueDictionary prices = new ValueDictionary("prices.csv", "price", List.of("cheap", "9.90", "free"));

      assertEquals("9.90", dictionaries(prices).valueOf(field("price", scalar("number"))).orElseThrow().value().json());
   }

   @Test
   void aDictionaryTargetsTheFieldOfTheSameNormalizedName() {
      ValueDictionary postalCodes = new ValueDictionary("postal-codes-fr.csv", "postal_code", List.of("59140"));

      assertTrue(dictionaries(postalCodes).valueOf(field("postalCode", scalar("string"))).isPresent());
      assertEquals(Optional.empty(), dictionaries(postalCodes).valueOf(field("postalCity", scalar("string"))));
   }

   @Test
   void theFirstDictionaryWithAValueOfTheTypeAnswers() {
      ValueDictionary words = new ValueDictionary("a-words.csv", "price", List.of("cheap"));
      ValueDictionary prices = new ValueDictionary("b-prices.csv", "price", List.of("9.90"));
      ValueDictionary others = new ValueDictionary("c-prices.csv", "price", List.of("1.10"));

      assertEquals(ValueOrigin.dictionary("b-prices.csv"),
            dictionaries(words, prices, others).valueOf(field("price", scalar("number"))).orElseThrow().origin());
   }

   @Test
   void theSameSeedDrawsTheSameValueAndFieldsDrawApart() {
      List<String> names = IntStream.range(0, 50).mapToObj(index -> "name-" + index).toList();
      ValueDictionary pastryNames = new ValueDictionary("pastry-names.csv", "name", names);
      ValueField first = field("name", scalar("string"));
      ValueField second = new ValueField(READ, ValuePath.requestBody().property("name"), "name", scalar("string"),
            Optional.empty());

      assertEquals(dictionaries(pastryNames).valueOf(first), dictionaries(pastryNames).valueOf(first));
      assertNotEquals(dictionaries(pastryNames).valueOf(first), dictionaries(pastryNames).valueOf(second));
      Set<String> drawn = IntStream.range(0, 200)
            .mapToObj(seed -> new TeamDictionaries(new Seed("s" + seed), List.of(pastryNames), new SeededDrawSource())
                  .valueOf(first).orElseThrow().value().json())
            .collect(Collectors.toSet());
      assertTrue(drawn.size() > 25, "values drawn over 200 seeds: " + drawn.size());
   }

   @Test
   void twoDictionariesWithTheSameValuesDrawApart() {
      List<String> names = IntStream.range(0, 50).mapToObj(index -> "name-" + index).toList();
      ValueField name = field("name", scalar("string"));

      assertNotEquals(dictionaries(new ValueDictionary("a.csv", "name", names)).valueOf(name).orElseThrow().value(),
            dictionaries(new ValueDictionary("b.csv", "name", names)).valueOf(name).orElseThrow().value());
   }

   @Test
   void aDictionaryOfRankThreeAnswersAfterTheContract() {
      assertEquals(ValueRank.DICTIONARY, dictionaries().rank());
   }

   @Test
   void theDictionariesWhoseFieldNoParameterOrPropertyHasAreUnused() {
      TeamDictionaries dictionaries = dictionaries(new ValueDictionary("names.csv", "pastry_name", List.of("Eclair")),
            new ValueDictionary("codes.csv", "code", List.of("C1")),
            new ValueDictionary("cities.yaml", "city", List.of("Lille")),
            new ValueDictionary("tags.csv", "tag", List.of("vegan")),
            new ValueDictionary("errors.csv", "detail", List.of("none")),
            new ValueDictionary("vat-numbers.yaml", "vatNumber", List.of("FR01404833048")));

      assertEquals(List.of(new UnusedDictionary("vat-numbers.yaml", "vatNumber")), dictionaries.unusedIn(contract()));
   }

   /**
    * GET /pastry/{pastryName}?code: a 200 of pastries whose address has a city and
    * whose tags are objects with a tag; a 404 whose body has a detail.
    */
   private static RestContract contract() {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("pastryName", scalar("string"));
      parameters.put("code", scalar("string"));
      SequencedMap<String, SchemaSpec> address = new LinkedHashMap<>();
      address.put("city", scalar("string"));
      SequencedMap<String, SchemaSpec> tag = new LinkedHashMap<>();
      tag.put("tag", scalar("string"));
      SequencedMap<String, SchemaSpec> pastry = new LinkedHashMap<>();
      pastry.put("address", object(address));
      pastry.put("tags", new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("array"),
            new SchemaMembers(Properties.none(), Optional.of(object(tag))))));
      SequencedMap<String, SchemaSpec> error = new LinkedHashMap<>();
      error.put("detail", scalar("string"));
      MediaType json = new MediaType("application/json");
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(
                  new ContractOperations(
                        List.of(new ContractOperation(READ,
                              new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                                    new ResponseSpecs(List.of(
                                          new ResponseSpec("200",
                                                Optional.of(new DeclaredContent(json,
                                                      new BodySpec(Optional.of(object(pastry)),
                                                            DeclaredExamples.none())))),
                                          new ResponseSpec("204", Optional.empty()),
                                          new ResponseSpec("404",
                                                Optional.of(new DeclaredContent(json,
                                                      new BodySpec(Optional.of(object(error)),
                                                            DeclaredExamples.none())))))))))),
                  new UnresolvedReferences(List.of())));
   }

   private static TeamDictionaries dictionaries(ValueDictionary... dictionaries) {
      return new TeamDictionaries(SEED, List.of(dictionaries), new SeededDrawSource());
   }

   private static ValueField field(String name, SchemaSpec schema) {
      return new ValueField(READ, ValuePath.responseBody().property(name), name, schema, Optional.empty());
   }

   private static SchemaSpec scalar(String type) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> properties) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties), Optional.empty())));
   }
}
