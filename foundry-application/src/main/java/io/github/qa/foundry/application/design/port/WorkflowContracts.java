package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.WorkflowContract;

/**
 * Gateway: « What does this contract offer an Arazzo workflow? » (E3.2, E3.4):
 * per operation its {@code operationId}, parameters, first success status, the
 * enumerated properties, {@code links} and named examples of that success.
 * Refuses any contract but OpenAPI 3.x with {@link ContractNotSupported}.
 */
public interface WorkflowContracts {
   WorkflowContract read(ContractDocument contract);
}
