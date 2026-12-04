package io.github.qa.foundry.application.feature.arazzoexamples;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;

/**
 * Order API 1.3 as the Background describes it, in the shape the contract
 * reader of a generation answers: each operation with its path parameters and
 * its success response, an order ({@code id} and a {@code status} the contract
 * enumerates) or a payment ({@code id}, its schema example {@code PAY-5531}).
 * The swagger-parser reading of the reference Order API 1.3 is proven by the
 * foundry-app tests.
 */
final class OrderApiRestContract {
   private static final Pattern PATH_PARAMETER = Pattern.compile("\\{([^}]+)}");
   private static final SchemaSpec TEXT = new SchemaSpec(DeclaredValues.none(),
         new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));

   private final SequencedMap<OperationKey, String> operations = new LinkedHashMap<>();
   private List<String> statuses = List.of();

   void operation(String key, String status) {
      operations.put(new OperationKey(key), status);
   }

   void statuses(List<String> values) {
      statuses = List.copyOf(values);
   }

   RestContract contract() {
      return new RestContract(ApiIdentity.of("Order API", "1.3"),
            new ContractPaths(
                  new ContractOperations(operations.entrySet().stream()
                        .map(operation -> operation(operation.getKey(), operation.getValue())).toList()),
                  new UnresolvedReferences(List.of())));
   }

   private ContractOperation operation(OperationKey key, String status) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      PATH_PARAMETER.matcher(key.value()).results().forEach(match -> parameters.put(match.group(1), TEXT));
      SchemaSpec body = key.value().contains("payment") ? payment() : order();
      return new ContractOperation(key,
            new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                  new ResponseSpecs(List
                        .of(new ResponseSpec(status, Optional.of(new DeclaredContent(new MediaType("application/json"),
                              new BodySpec(Optional.of(body), DeclaredExamples.none()))))))));
   }

   private SchemaSpec order() {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("id", TEXT);
      properties.put("status",
            new SchemaSpec(
                  new DeclaredValues(Optional.empty(),
                        new EnumeratedValues(
                              statuses.stream().map(value -> new ExampleValue("\"" + value + "\"")).toList())),
                  new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
      return object(properties, List.of("id", "status"));
   }

   /** A payment, its {@code id} declaring the example {@code PAY-5531}. */
   private static SchemaSpec payment() {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("id",
            new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue("\"PAY-5531\"")), EnumeratedValues.none()),
                  new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
      return object(properties, List.of("id"));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> properties, List<String> required) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, required), Optional.empty())));
   }
}
