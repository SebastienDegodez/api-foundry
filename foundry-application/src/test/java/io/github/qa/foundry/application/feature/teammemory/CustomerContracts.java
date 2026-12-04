package io.github.qa.foundry.application.feature.teammemory;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredValues;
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

/**
 * The contract of the team memory scenarios in business words: « API Customers
 * » whose operation « créer un client » receives a customer whose identifier
 * declares no example, so that no rank before the memory gives it.
 */
final class CustomerContracts {
   static final OperationKey CREATE_CUSTOMER = new OperationKey("POST /customers");

   private CustomerContracts() {
   }

   static ContractDocument document(RestContract contract) {
      return new ContractDocument(contract.api().displayName() + ".yaml", "contrat " + contract.api().displayName());
   }

   static RestContract customers() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("id", new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.none())));
      SequencedMap<String, SchemaSpec> body = new LinkedHashMap<>();
      body.put("customer", object(customer));
      return new RestContract(ApiIdentity.of("API Customers", "1.0"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(CREATE_CUSTOMER,
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(object(body))),
                              new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty()))))))),
                  new UnresolvedReferences(List.of())));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> fields) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), new SchemaMembers(new Properties(fields), Optional.empty())));
   }
}
