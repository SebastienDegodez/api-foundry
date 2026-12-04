package io.github.qa.foundry.infrastructure.openapi;

import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperations;
import io.github.qa.foundry.domain.design.WorkflowSource;
import java.util.List;

/**
 * Reads with swagger-parser what an Arazzo workflow needs from an OpenAPI 3.x
 * contract (Anti-Corruption Layer).
 */
public final class SwaggerWorkflowContracts implements WorkflowContracts {
   @Override
   public WorkflowContract read(ContractDocument document) {
      return new WorkflowContract(new WorkflowSource("", ""), new WorkflowOperations(List.of()));
   }
}
