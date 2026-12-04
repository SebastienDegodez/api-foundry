package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.WorkflowContract;
import java.util.function.Supplier;

/**
 * Double of the {@code WorkflowContracts} gateway: answers the contract the
 * Background describes, whatever document is read. The swagger-parser adapter
 * is proven by the foundry-infrastructure tests on the reference Order API 1.3.
 */
public final class PreparedWorkflowContracts implements WorkflowContracts {
   private final Supplier<WorkflowContract> contract;

   public PreparedWorkflowContracts(Supplier<WorkflowContract> contract) {
      this.contract = contract;
   }

   @Override
   public WorkflowContract read(ContractDocument document) {
      return contract.get();
   }
}
