package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaSpec;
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
final class ContractMother {
   private static final Map<String, OperationKey> OPERATIONS = Map.of("lister les pâtisseries",
         new OperationKey("GET /pastry"), "lire une pâtisserie", new OperationKey("GET /pastry/{name}"),
         "modifier une pâtisserie", new OperationKey("PATCH /pastry/{name}"), "créer une commande",
         new OperationKey("POST /orders"), "lire une commande", new OperationKey("GET /orders/{id}"));

   private static final SchemaSpec OBJECT = new SchemaSpec("object", null, List.of(), null, Map.of(), List.of(), null);

   private ContractMother() {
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

   static RestContract restContract(String contractName, List<OperationKey> operations) {
      int lastSpace = contractName.lastIndexOf(' ');
      String apiName = contractName.substring(0, lastSpace);
      String apiVersion = contractName.substring(lastSpace + 1);
      List<ContractOperation> contractOperations = operations.stream().map(key -> new ContractOperation(key, Map.of(),
            Optional.empty(), List.of(new ResponseSpec("200", "application/json", OBJECT, Map.of())))).toList();
      return new RestContract(apiName, apiVersion, contractOperations, List.of());
   }
}
