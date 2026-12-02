package io.github.qa.foundry.application.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The overview of a loaded REST contract. AC-04 only refuses a contract; the
 * overview of an accepted one is shown on the web page of S5, outside the
 * use-case scenarios.
 */
class InspectContractTest {

   @Test
   void showsTheApiNameVersionAndOperationsOfARestContract() {
      List<OperationKey> operations = List.of(new OperationKey("GET /pastry"),
            new OperationKey("PATCH /pastry/{name}"));
      RestContract contract = new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(new ContractOperations(operations.stream()
                  .map(key -> new ContractOperation(key, new OperationSpec(
                        new RequestSpec(ParameterSpecs.none(), Optional.empty()), new ResponseSpecs(List.of()))))
                  .toList()), new UnresolvedReferences(List.of())));
      InspectContractHandler inspectContract = new InspectContractHandler(document -> contract);

      ContractOverview overview = inspectContract
            .handle(new InspectContract(new ContractDocument("api-pastry-2.0.yaml", "openapi: 3.0.3")));

      assertEquals(new ContractOverview("API Pastry", "2.0", operations), overview);
   }
}
