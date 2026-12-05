package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A type that admits {@code null} ({@code nullable: true} in OpenAPI 3.0,
 * {@code type: [string, "null"]} in 3.1) puts an observed {@code null} in its
 * valid partition; a type that does not, outside it (E2.16).
 */
class NullableTypeTest {
   @ParameterizedTest(name = "{0} nullable {1}: {2} is {3}")
   @CsvSource(delimiter = '|', value = {"string|true|null|valid", "string|false|null|outside",
         "integer|true|null|valid", "integer|false|null|outside", "integer|true|\"7\"|outside", "integer|true|7|valid",
         "string|true|\"tarte\"|valid"})
   void aNullableTypeAdmitsNullAndStillRefusesAnotherType(String type, boolean nullable, String json,
         String partition) {
      SchemaSpec schema = new SchemaSpec(
            new DeclaredValues(Optional.empty(), new EnumeratedValues(java.util.List.of())),
            new SchemaStructure(new SchemaType(new DeclaredType(type, nullable), null), SchemaMembers.none()));

      assertEquals(partition, FieldPartition.of(schema, Optional.of(new ExampleValue(json))).text());
   }
}
