package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;

/** Read model: the APIs Microcks offers as input contracts (E1.1). */
public record ImportedApis(List<ApiIdentity> apis) {
   public ImportedApis {
      apis = List.copyOf(apis);
   }
}
