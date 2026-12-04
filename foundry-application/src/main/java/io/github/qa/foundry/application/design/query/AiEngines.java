package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.List;
import java.util.Optional;

/**
 * Read model of zone 6 of the Context screen (E4.5): the engines the instance
 * enables, and the one the team space chose when the instance enables it.
 */
public record AiEngines(List<EnabledEngine> engines, Optional<AiProvider> chosen) {
   public AiEngines {
      engines = List.copyOf(engines);
   }
}
