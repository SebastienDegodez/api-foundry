package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.RestContract;

/**
 * Reads a contract document as a REST contract; refuses any contract but
 * OpenAPI 3.x with {@link ContractNotSupported} (E1.11).
 */
public interface ContractReader {
   RestContract read(ContractDocument document);
}
