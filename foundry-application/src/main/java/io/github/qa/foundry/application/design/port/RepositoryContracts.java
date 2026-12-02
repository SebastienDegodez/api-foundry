package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import java.util.Optional;

/**
 * Gateway to the git repositories contracts are read from (E1.1): « Give me the
 * content of this file on this branch. » None when the branch holds no such
 * file or the repository is not reached by Foundry's identity on its forge;
 * {@link RepositoryUnavailable} when the forge does not answer.
 */
public interface RepositoryContracts {
   Optional<ContractDocument> contractAt(ContractLocation location);
}
