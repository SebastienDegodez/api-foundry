package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamAiChoices;
import java.util.Optional;

/** Handles {@link RetrieveAiChoice} from the team space's own folder (E4.5). */
public final class RetrieveAiChoiceHandler {
   private final TeamAiChoices choices;

   public RetrieveAiChoiceHandler(TeamAiChoices choices) {
      this.choices = choices;
   }

   public AiChoice handle(RetrieveAiChoice query) {
      return new AiChoice(Optional.empty());
   }
}
