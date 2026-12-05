package io.github.qa.foundry.app.design;

import io.github.qa.foundry.application.design.query.ListAlgorithmsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the algorithm list of the Context screen (E1.12): the
 * catalogue loaded at start-up, and the algorithms each team space's
 * {@code config.yaml} switched off.
 */
@Singleton
public class AlgorithmWiring {
   @Produces
   @Singleton
   ListAlgorithmsHandler listAlgorithms(AlgorithmCatalog catalog, TeamFolder teamFolder) {
      return new ListAlgorithmsHandler(catalog, new RetrieveDisabledAlgorithmsHandler(teamFolder));
   }
}
