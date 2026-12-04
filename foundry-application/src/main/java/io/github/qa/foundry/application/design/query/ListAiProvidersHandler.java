package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiEngine;
import java.util.List;

/** Handles {@link ListAiProviders}: the engines the instance enables (E4.5). */
public final class ListAiProvidersHandler {
   private final AiEngine engine;

   public ListAiProvidersHandler(AiEngine engine) {
      this.engine = engine;
   }

   public AiProviders handle(ListAiProviders query) {
      return new AiProviders(List.of());
   }
}
