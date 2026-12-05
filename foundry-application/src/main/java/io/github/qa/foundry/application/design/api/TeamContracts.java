package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.List;
import java.util.Optional;

/**
 * Published language: the contracts of a team space, Microcks' first then the
 * repository's, and the sources that did not answer
 * ({@value TeamContract#MICROCKS}, {@value TeamContract#GIT}) (E1.9, §11
 * Innocuité), and the repository its git contracts were read from (none when no
 * repository was read), so that their audits are checked against it (§11
 * Isolation).
 */
public record TeamContracts(List<TeamContract> contracts, List<String> unreached, Optional<RepositoryName> repository) {
   public TeamContracts {
      contracts = List.copyOf(contracts);
      unreached = List.copyOf(unreached);
   }
}
