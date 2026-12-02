package io.github.qa.foundry.application.feature.gherkintraceability;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.NumericRange;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaConstraints;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the contract of gherkin-traceability.feature in business words: «
 * Pastry Orders 1.0 », reading a pastry by its name and ordering one whose size
 * follows a pattern. No request field declares a value, so a scenario row's
 * value is the one the example takes (rank 2 of PRD §9).
 */
final class GherkinContracts {
   static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");
   static final OperationKey ORDER_PASTRY = new OperationKey("POST /orders");
   static final ContractDocument DOCUMENT = new ContractDocument("pastry-orders-1.0.yaml", "contrat Pastry Orders");

   private static final Map<String, OperationKey> OPERATIONS = Map.of("lire une pâtisserie", READ_PASTRY,
         "commander une pâtisserie", ORDER_PASTRY);
   private static final MediaType JSON = new MediaType("application/json");

   private GherkinContracts() {
   }

   static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return key;
   }

   static RestContract pastryOrders(String sizePattern) {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("name", text(SchemaConstraints.none()));
      fields.put("size", text(new SchemaConstraints(NumericRange.none(), Optional.of(sizePattern))));
      SchemaSpec pastry = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, List.of("name", "size")), Optional.empty())));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", text(SchemaConstraints.none()));
      return new RestContract(ApiIdentity.of("Pastry Orders", "1.0"),
            new ContractPaths(
                  new ContractOperations(List.of(
                        new ContractOperation(READ_PASTRY,
                              new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                                    response("200", pastry))),
                        new ContractOperation(ORDER_PASTRY, new OperationSpec(
                              new RequestSpec(ParameterSpecs.none(), Optional.of(pastry)), response("201", pastry))))),
                  new UnresolvedReferences(List.of())));
   }

   private static ResponseSpecs response(String status, SchemaSpec body) {
      return new ResponseSpecs(List.of(new ResponseSpec(status,
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(body), DeclaredExamples.none()))))));
   }

   private static SchemaSpec text(SchemaConstraints constraints) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()),
            constraints);
   }
}
