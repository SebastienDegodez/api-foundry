package io.github.qa.foundry.cli;

import io.github.qa.foundry.domain.design.ContractDocument;

/**
 * Where {@code --contract} reads the input contract (E1.1): one implementation
 * per scheme, so a new source is one more class.
 */
interface ContractSource {
   ContractDocument read();
}
