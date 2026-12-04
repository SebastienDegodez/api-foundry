package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamAiChoices;

/**
 * Handles {@link RetrieveAiChoice} from the team space's own folder, read again
 * on every call: the provider its {@code config.yaml} names, none when it
 * allows no AI (E4.5).
 */
public final class RetrieveAiChoiceHandler {
   private final TeamAiChoices choices;

   public RetrieveAiChoiceHandler(TeamAiChoices choices) {
      this.choices = choices;
   }

   public AiChoice handle(RetrieveAiChoice query) {
      return new AiChoice(choices.aiProviderOf(query.teamSpaceId()));
   }
}
