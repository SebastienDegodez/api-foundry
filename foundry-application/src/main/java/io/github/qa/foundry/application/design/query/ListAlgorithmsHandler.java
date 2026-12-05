package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithms;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import java.util.List;

/**
 * Handles {@link ListAlgorithms}: the algorithms of the catalogue loaded when
 * Foundry started, each on unless the team space's own configuration switched
 * its identifier off (E1.12, §11 Isolation). It changes nothing.
 */
public final class ListAlgorithmsHandler {
   private final AlgorithmCatalog catalog;
   private final RetrieveDisabledAlgorithmsHandler disabled;

   public ListAlgorithmsHandler(AlgorithmCatalog catalog, RetrieveDisabledAlgorithmsHandler disabled) {
      this.catalog = catalog;
      this.disabled = disabled;
   }

   public AlgorithmList handle(ListAlgorithms query) {
      List<String> off = disabled.handle(new RetrieveDisabledAlgorithms(query.teamSpaceId()));
      return new AlgorithmList(
            catalog.algorithms().stream().map(reference -> new AlgorithmList.AlgorithmRow(reference.id(),
                  reference.version(), !off.contains(reference.id()))).toList());
   }
}
