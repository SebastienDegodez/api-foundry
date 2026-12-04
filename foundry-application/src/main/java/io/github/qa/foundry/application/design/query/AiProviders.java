package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.EnabledEngine;
import java.util.List;

/**
 * Read model of zone 2 of the Administration screen (E4.5): every engine the
 * instance enables, its connection and the team spaces it serves.
 */
public record AiProviders(List<EnabledEngine> engines) {
   public AiProviders {
      engines = List.copyOf(engines);
   }
}
