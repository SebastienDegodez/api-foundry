package io.github.qa.foundry.application.feature.pipelinegeneration;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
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
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The Order API 1.0 of Karim's pipeline: six operations, of which four declare
 * an error response (POST /orders a 409, the three operations on one order a
 * 404) and two none (GET /orders, POST /orders/{id}/cancel). The same contract
 * is the reference dataset {@code order-api-1.0} of foundry-cli, read there by
 * the real OpenAPI reader.
 */
final class OrderApiContract {
   static final String NAME = "Order API 1.0";

   private static final MediaType JSON = new MediaType("application/json");

   private OrderApiContract() {
   }

   static ContractDocument document() {
      return new ContractDocument("openapi.yaml", "contrat " + NAME);
   }

   static RestContract restContract() {
      return new RestContract(ApiIdentity.of("Order API", "1.0"), new ContractPaths(
            new ContractOperations(List.of(operation("GET /orders", "200"), operation("POST /orders", "201", "409"),
                  operation("GET /orders/{id}", "200", "404"), operation("PUT /orders/{id}", "200", "404"),
                  operation("DELETE /orders/{id}", "204", "404"), operation("POST /orders/{id}/cancel", "200"))),
            new UnresolvedReferences(List.of())));
   }

   private static ContractOperation operation(String key, String success, String... errors) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      if (key.contains("{id}")) {
         parameters.put("id",
               new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue("\"O-2001\"")), EnumeratedValues.none()),
                     new SchemaStructure(SchemaType.of("string"), SchemaMembers.none())));
      }
      List<ResponseSpec> responses = new ArrayList<>();
      responses.add(new ResponseSpec(success, "204".equals(success) ? Optional.empty() : Optional.of(body())));
      for (String error : errors) {
         responses.add(new ResponseSpec(error, Optional.empty()));
      }
      return new ContractOperation(new OperationKey(key), new OperationSpec(
            new RequestSpec(new ParameterSpecs(parameters), Optional.empty()), new ResponseSpecs(responses)));
   }

   private static DeclaredExamples examples() {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("order", new ExampleValue("{\"id\":\"O-2001\",\"status\":\"PLACED\"}"));
      return new DeclaredExamples(examples);
   }

   private static DeclaredContent body() {
      return new DeclaredContent(JSON, new BodySpec(Optional.of(
            new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()))),
            examples()));
   }
}
