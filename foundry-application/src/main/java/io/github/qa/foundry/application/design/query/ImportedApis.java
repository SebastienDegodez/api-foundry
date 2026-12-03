package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.OwnedApi;
import java.util.List;

/**
 * Read model: the APIs Microcks offers as input contracts (E1.1), every one of
 * them whatever its owner, each with its owner and labels (API ownership rule).
 */
public record ImportedApis(List<OwnedApi> apis) {
   public ImportedApis {
      apis = List.copyOf(apis);
   }
}
