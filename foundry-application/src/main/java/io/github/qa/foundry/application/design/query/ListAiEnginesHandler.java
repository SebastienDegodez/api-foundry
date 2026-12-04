package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoice;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import java.util.List;

/**
 * Handles {@link ListAiEngines}: the engines the instance enables for the team
 * space, and the one it chose among them (E4.5, §11 Isolation). A provider
 * enabled for other team spaces only is never listed, and a choice of a
 * provider not enabled for it is no choice.
 */
public final class ListAiEnginesHandler {
   private final AiEngine engine;
   private final RetrieveAiChoiceHandler retrieveChoice;

   public ListAiEnginesHandler(AiEngine engine, RetrieveAiChoiceHandler retrieveChoice) {
      this.engine = engine;
      this.retrieveChoice = retrieveChoice;
   }

   public AiEngines handle(ListAiEngines query) {
      List<EnabledEngine> engines = engine.enabled().stream()
            .filter(enabled -> enabled.spaces().admits(query.teamSpaceId())).toList();
      return new AiEngines(engines, retrieveChoice.handle(new RetrieveAiChoice(query.teamSpaceId())).provider()
            .filter(chosen -> engines.stream().anyMatch(enabled -> enabled.provider().equals(chosen))));
   }
}
