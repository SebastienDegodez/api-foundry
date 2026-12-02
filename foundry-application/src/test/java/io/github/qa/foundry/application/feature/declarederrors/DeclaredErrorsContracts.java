package io.github.qa.foundry.application.feature.declarederrors;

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
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the one-operation contracts the scenarios of declared-errors.feature
 * name, in business words. The operation declares its success response; the
 * scenario adds what it decides: a « non trouvée » response, a required field
 * in a format with a validation error response, or no error response at all.
 * The values the scenarios do not decide are those of the reference contracts
 * of foundry-app (API Pastry 2.0, Order API 1.3, Payment API 2.1).
 */
final class DeclaredErrorsContracts {
   static final String NOT_FOUND = "404";
   static final String VALIDATION_ERROR = "400";

   private static final MediaType JSON = new MediaType("application/json");
   private static final Map<String, OperationKey> OPERATIONS = Map.of("lire une pâtisserie",
         new OperationKey("GET /pastry/{name}"), "créer une commande", new OperationKey("POST /orders"),
         "supprimer un paiement", new OperationKey("DELETE /payments/{paymentId}"));
   private static final Map<String, String> PATH_PARAMETER_VALUES = Map.of("lire une pâtisserie", "\"Millefeuille\"",
         "supprimer un paiement", "\"PAY-2026-0042\"");
   private static final Map<String, String> SUCCESS_STATUS = Map.of("GET", "200", "POST", "201", "DELETE", "204");

   private DeclaredErrorsContracts() {
   }

   static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return key;
   }

   static ContractDocument document(String contractName) {
      return new ContractDocument(contractName + ".yaml", "contrat " + contractName);
   }

   /** The value the contract declares for the path parameter of an operation. */
   static String declaredPathValue(String businessName) {
      return PATH_PARAMETER_VALUES.get(businessName);
   }

   /** An operation declaring its success response and a « non trouvée » one. */
   static RestContract withNotFound(String contractName, String businessName) {
      return contract(contractName, businessName, Optional.empty(),
            List.of(new ResponseSpec(NOT_FOUND, Optional.empty())));
   }

   /**
    * An operation whose request body requires the field at {@code fieldPath} in
    * {@code format}, declaring a validation error response.
    */
   static RestContract withRequiredFormattedField(String contractName, String businessName, String fieldPath,
         String format) {
      String[] names = fieldPath.split("\\.");
      SchemaSpec field = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", format), SchemaMembers.none()));
      for (int depth = names.length - 1; depth >= 0; depth--) {
         SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
         properties.put(names[depth], field);
         field = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
               new SchemaMembers(new Properties(properties, List.of(names[depth])), Optional.empty())));
      }
      SchemaSpec body = new SchemaSpec(
            new DeclaredValues(Optional.of(new ExampleValue(nested(names, "\"lea.durand@example.com\""))),
                  EnumeratedValues.none()),
            field.structure());
      ResponseSpec problem = new ResponseSpec(VALIDATION_ERROR, Optional.of(new DeclaredContent(JSON,
            new BodySpec(Optional.of(object()), declared("{\"title\":\"Invalid order\",\"status\":400}")))));
      return contract(contractName, businessName, Optional.of(body), List.of(problem));
   }

   /** An operation declaring its success response only. */
   static RestContract withoutErrorResponse(String contractName, String businessName) {
      return contract(contractName, businessName, Optional.empty(), List.of());
   }

   private static RestContract contract(String contractName, String businessName, Optional<SchemaSpec> body,
         List<ResponseSpec> errorResponses) {
      OperationKey key = operation(businessName);
      String verb = key.value().substring(0, key.value().indexOf(' '));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      Optional.ofNullable(PATH_PARAMETER_VALUES.get(businessName)).ifPresent(
            value -> parameters.put(key.value().substring(key.value().indexOf('{') + 1, key.value().indexOf('}')),
                  new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue(value)), EnumeratedValues.none()),
                        new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()))));
      List<ResponseSpec> responses = new ArrayList<>();
      String success = SUCCESS_STATUS.get(verb);
      responses.add(new ResponseSpec(success,
            "204".equals(success)
                  ? Optional.empty()
                  : Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(object()), declared("{}"))))));
      responses.addAll(errorResponses);
      int lastSpace = contractName.lastIndexOf(' ');
      return new RestContract(
            ApiIdentity.of(contractName.substring(0, lastSpace), contractName.substring(lastSpace + 1)),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(key, new OperationSpec(
                        new RequestSpec(new ParameterSpecs(parameters), body), new ResponseSpecs(responses))))),
                  new UnresolvedReferences(List.of())));
   }

   private static String nested(String[] names, String leaf) {
      String json = leaf;
      for (int depth = names.length - 1; depth >= 0; depth--) {
         json = "{\"" + names[depth] + "\":" + json + "}";
      }
      return json;
   }

   private static SchemaSpec object() {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));
   }

   private static DeclaredExamples declared(String json) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("example", new ExampleValue(json));
      return new DeclaredExamples(examples);
   }
}
