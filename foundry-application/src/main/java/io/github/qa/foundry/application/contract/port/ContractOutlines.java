package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractOutline;

/**
 * Gateway: « Give me the outline of this contract text. » (E1.9) Refuses with
 * {@link ContractNotReadable} a text that is not an OpenAPI 3.x document in
 * YAML or JSON.
 */
@FunctionalInterface
public interface ContractOutlines {
   ContractOutline outline(String content);
}
