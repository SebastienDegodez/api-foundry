package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import java.util.List;
import java.util.Optional;

/** Handles {@link ListAiEngines}. */
public final class ListAiEnginesHandler {
   private final AiEngine engine;
   private final RetrieveAiChoiceHandler retrieveChoice;

   public ListAiEnginesHandler(AiEngine engine, RetrieveAiChoiceHandler retrieveChoice) {
      this.engine = engine;
      this.retrieveChoice = retrieveChoice;
   }

   public AiEngines handle(ListAiEngines query) {
      return new AiEngines(List.of(), Optional.empty());
   }
}
