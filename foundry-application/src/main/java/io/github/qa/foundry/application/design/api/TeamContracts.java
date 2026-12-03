package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published language: the contracts of a team space, Microcks' first then the
 * repository's, and the sources that did not answer
 * ({@value TeamContract#MICROCKS}, {@value TeamContract#GIT}) (E1.9, §11
 * Innocuité).
 */
public record TeamContracts(List<TeamContract> contracts, List<String> unreached) {
   public TeamContracts {
      contracts = List.copyOf(contracts);
      unreached = List.copyOf(unreached);
   }
}
