package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import java.util.List;

/**
 * Handles {@link ListAiEngines}: the engines the instance enables and the one
 * the team space chose, when the instance enables it (E4.5).
 */
public final class ListAiEnginesHandler {
   private final AiEngine engine;
   private final RetrieveAiChoiceHandler retrieveChoice;

   public ListAiEnginesHandler(AiEngine engine, RetrieveAiChoiceHandler retrieveChoice) {
      this.engine = engine;
      this.retrieveChoice = retrieveChoice;
   }

   public AiEngines handle(ListAiEngines query) {
      List<EnabledEngine> engines = engine.enabled();
      return new AiEngines(engines, retrieveChoice.handle(new RetrieveAiChoice(query.teamSpaceId())).provider()
            .filter(chosen -> engines.stream().anyMatch(enabled -> enabled.provider().equals(chosen))));
   }
}
