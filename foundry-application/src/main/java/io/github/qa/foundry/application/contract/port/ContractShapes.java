package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractShape;

/**
 * Port of the shape of a contract text (E1.14): its version and the facts its
 * consumers rely on, read in the text alone, without fetching any reference.
 * Refuses with {@link ContractNotReadable} a text that is not an OpenAPI 3.x
 * document.
 */
public interface ContractShapes {
   ContractShape shape(String content);
}
