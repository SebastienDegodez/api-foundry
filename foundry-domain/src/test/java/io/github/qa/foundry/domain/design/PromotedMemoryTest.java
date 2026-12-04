package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Rank 4 of PRD §9, the promoted memory of a team (E4.2): a file of
 * {@code .foundry/memory/} targets the fields whose path ends with its field,
 * segment by segment, ignoring case; the first file holding a value of the
 * field's type answers, drawn with the team's seed, and is cited.
 */
class PromotedMemoryTest {
   private static final Seed SEED = new Seed("4211");
   private static final OperationKey CREATE = new OperationKey("POST /customers");
   private static final MemoryFile CUSTOMERS = new MemoryFile("customers.yaml", "customer.id",
         List.of("CUS-10001", "CUS-20931"));

   @ParameterizedTest
   @ValueSource(strings = {"request.body.customer.id", "response.body[0].customer.id", "request.body.order.Customer.ID",
         "request.parameters.customer.id", "response.body.items[3].customer.id"})
   void aFileTargetsAFieldWhosePathEndsWithItsField(String path) {
      ResolvedValue value = memory(CUSTOMERS).valueOf(field(path, "string")).orElseThrow();

      assertEquals(ValueOrigin.memory("customers.yaml"), value.origin());
      assertTrue(Set.of("\"CUS-10001\"", "\"CUS-20931\"").contains(value.value().json()), value.value().json());
   }

   @ParameterizedTest
   @ValueSource(strings = {"request.body.id", "request.body.customer", "request.body.customer.identifier",
         "request.body.mycustomer.id", "request.body"})
   void aFileDoesNotTargetAnotherField(String path) {
      assertEquals(Optional.empty(), memory(CUSTOMERS).valueOf(field(path, "string")));
      assertEquals(List.of(), memory(CUSTOMERS).alternativesOf(field(path, "string")).toList());
   }

   @Test
   void aFileWithoutFieldTargetsNothing() {
      MemoryFile blank = new MemoryFile("blank.yaml", " . ", List.of("x"));

      assertEquals(Optional.empty(), memory(blank).valueOf(field("request.body.id", "string")));
   }

   @Test
   void theEmptySegmentsOfAFileFieldAreIgnored() {
      MemoryFile doubled = new MemoryFile("doubled.yaml", "customer..id", List.of("CUS-1"));

      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("\"CUS-1\""), ValueOrigin.memory("doubled.yaml"))),
            memory(doubled).valueOf(field("request.body.customer.id", "string")));
   }

   // Each file draws apart, keyed by its own source, as dictionaries do
   @Test
   void twoFilesOfTheSameValuesDrawApart() {
      List<String> values = java.util.stream.IntStream.range(0, 50).mapToObj(index -> "CUS-" + index).toList();
      ValueField customer = field("request.body.customer.id", "string");

      Set<Boolean> same = java.util.stream.IntStream.range(0, 20)
            .mapToObj(seed -> new PromotedMemory(new Seed("s" + seed),
                  List.of(new MemoryFile("a.yaml", "customer.id", values)), new SeededDrawSource()).valueOf(customer)
                  .orElseThrow().value()
                  .equals(new PromotedMemory(new Seed("s" + seed),
                        List.of(new MemoryFile("b.yaml", "customer.id", values)), new SeededDrawSource())
                        .valueOf(customer).orElseThrow().value()))
            .collect(Collectors.toSet());
      assertTrue(same.contains(false), "the files a.yaml and b.yaml always drew the same value");
   }

   @Test
   void theFirstFileHoldingAValueOfTheTypeAnswers() {
      MemoryFile words = new MemoryFile("a.yaml", "order.quantity", List.of("many"));
      MemoryFile numbers = new MemoryFile("b.yaml", "quantity", List.of("3"));

      ResolvedValue value = memory(words, numbers).valueOf(field("request.body.order.quantity", "integer"))
            .orElseThrow();

      assertEquals(new ResolvedValue(new ExampleValue("3"), ValueOrigin.memory("b.yaml")), value);
   }

   @Test
   void theSameSeedDrawsTheSameValueAndTheAlternativesAreEveryValueOnce() {
      ValueField customer = field("request.body.customer.id", "string");

      assertEquals(memory(CUSTOMERS).valueOf(customer), memory(CUSTOMERS).valueOf(customer));
      assertEquals(Set.of("\"CUS-10001\"", "\"CUS-20931\""),
            memory(CUSTOMERS).alternativesOf(customer).map(value -> value.value().json()).collect(Collectors.toSet()));
      assertEquals(List.of(ValueOrigin.memory("customers.yaml"), ValueOrigin.memory("customers.yaml")),
            memory(CUSTOMERS).alternativesOf(customer).map(ResolvedValue::origin).toList());
   }

   @Test
   void itAnswersAtRankFourCitingItsFile() {
      assertEquals(ValueRank.MEMORY, memory(CUSTOMERS).rank());
      assertEquals(new ValueOrigin(ValueRank.MEMORY, "memory customers.yaml"), ValueOrigin.memory("customers.yaml"));
   }

   private static PromotedMemory memory(MemoryFile... files) {
      return new PromotedMemory(SEED, List.of(files), new SeededDrawSource());
   }

   private static ValueField field(String path, String type) {
      String name = path.substring(path.lastIndexOf('.') + 1);
      return new ValueField(CREATE, new ValuePath(path), name,
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none())),
            Optional.empty());
   }
}
