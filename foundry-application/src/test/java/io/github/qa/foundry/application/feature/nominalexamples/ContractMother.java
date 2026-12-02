package io.github.qa.foundry.application.feature.nominalexamples;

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
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Builds the contracts the scenarios name, in business words: a contract « API
 * Pastry 2.0 » and its operations « lire une pâtisserie »… Each operation
 * declares one success response with an object schema; no value of it decides
 * an outcome the scenarios assert.
 */
public final class ContractMother {
   private static final Map<String, OperationKey> OPERATIONS = Map.of("lister les pâtisseries",
         new OperationKey("GET /pastry"), "lire une pâtisserie", new OperationKey("GET /pastry/{name}"),
         "modifier une pâtisserie", new OperationKey("PATCH /pastry/{name}"), "créer une commande",
         new OperationKey("POST /orders"), "lire une commande", new OperationKey("GET /orders/{id}"));

   private static final SchemaSpec OBJECT = new SchemaSpec(DeclaredValues.none(),
         new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));

   private ContractMother() {
   }

   public static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return key;
   }

   public static ContractDocument document(String contractName) {
      return new ContractDocument(contractName + ".yaml", "contrat " + contractName);
   }

   public static RestContract restContract(String contractName, List<OperationKey> operations) {
      int lastSpace = contractName.lastIndexOf(' ');
      String apiName = contractName.substring(0, lastSpace);
      String apiVersion = contractName.substring(lastSpace + 1);
      List<ContractOperation> contractOperations = operations
            .stream().map(
                  key -> new ContractOperation(key,
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                              new ResponseSpecs(
                                    List.of(new ResponseSpec("200",
                                          Optional.of(new DeclaredContent(new MediaType("application/json"),
                                                new BodySpec(Optional.of(OBJECT), DeclaredExamples.none())))))))))
            .toList();
      return new RestContract(ApiIdentity.of(apiName, apiVersion),
            new ContractPaths(new ContractOperations(contractOperations), new UnresolvedReferences(List.of())));
   }
}
