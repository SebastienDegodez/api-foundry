package io.github.qa.foundry.application.feature.generatescenarios;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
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
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the contract of generate-scenarios.feature in business words: « Claims
 * API 0.9 », reading, declaring and closing a claim, each answering the claim.
 */
final class ClaimsContracts {
   static final ContractDocument DOCUMENT = new ContractDocument("claims-api-0.9.yaml", "contrat Claims API");

   private static final Map<String, OperationKey> OPERATIONS = Map.of("lire un sinistre",
         new OperationKey("GET /claims/{claimId}"), "déclarer un sinistre", new OperationKey("POST /claims"),
         "clore un sinistre", new OperationKey("POST /claims/{claimId}/close"));
   private static final MediaType JSON = new MediaType("application/json");

   private ClaimsContracts() {
   }

   static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue du contrat Claims : " + businessName);
      }
      return key;
   }

   static RestContract claims(List<String> businessNames) {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("id", text());
      SchemaSpec claim = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, List.of("id")), Optional.empty())));
      return new RestContract(ApiIdentity.of("Claims API", "0.9"),
            new ContractPaths(
                  new ContractOperations(
                        businessNames.stream().map(name -> operation(operation(name), claim)).toList()),
                  new UnresolvedReferences(List.of())));
   }

   private static ContractOperation operation(OperationKey key, SchemaSpec claim) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      if (key.value().contains("{claimId}")) {
         parameters.put("claimId", text());
      }
      return new ContractOperation(key,
            new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional
                        .of(new DeclaredContent(JSON, new BodySpec(Optional.of(claim), DeclaredExamples.none()))))))));
   }

   private static SchemaSpec text() {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));
   }
}
