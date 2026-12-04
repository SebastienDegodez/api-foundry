package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredValues;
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
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the REST contracts the coverage scenarios name: each operation with
 * the parameters it declares, each a {@code string}, and one response without
 * body; nothing else of the contract decides the coverage. swagger-parser's
 * reading is proven by the foundry-infrastructure and foundry-app tests.
 */
final class CoverageContracts {
   private static final SchemaSpec TEXT = new SchemaSpec(DeclaredValues.none(),
         new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));

   private CoverageContracts() {
   }

   /** The contract of that API, its operations each with its parameter names. */
   static RestContract contract(ApiIdentity api, Map<String, List<String>> operations) {
      return new RestContract(api,
            new ContractPaths(
                  new ContractOperations(operations.entrySet().stream()
                        .map(operation -> new ContractOperation(new OperationKey(operation.getKey()),
                              new OperationSpec(new RequestSpec(parameters(operation.getValue()), Optional.empty()),
                                    new ResponseSpecs(List.of(new ResponseSpec("200", Optional.empty()))))))
                        .toList()),
                  new UnresolvedReferences(List.of())));
   }

   private static ParameterSpecs parameters(List<String> names) {
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      names.forEach(name -> parameters.put(name, TEXT));
      return new ParameterSpecs(parameters);
   }
}
