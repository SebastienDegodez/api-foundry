package io.github.qa.foundry.application.design.query;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.aigapfilling.InMemoryTeamAiChoices;
import io.github.qa.foundry.application.feature.aigapfilling.SimulatedAiEngine;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The engines a team space is offered (E4.5, story #57 AC-02): those the
 * instance enables for it, and its choice only when it is one of them.
 */
class ListAiEnginesHandlerTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final AiProvider COPILOT = new AiProvider("copilot-cli");
   private static final AiProvider OPENAI = new AiProvider("openai");

   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryTeamAiChoices choices = new InMemoryTeamAiChoices();
   private final ListAiEnginesHandler handler = new ListAiEnginesHandler(engine, new RetrieveAiChoiceHandler(choices));

   @Test
   void aSpaceSeesItsChoiceWhenTheInstanceEnablesItForThatSpace() {
      engine.enable(COPILOT, "gpt-4.1");
      engine.enable(OPENAI, "gpt-4o-mini", EnabledSpaces.only(List.of(PAYMENTS)));
      choices.choose(PAYMENTS, OPENAI);
      choices.choose(CLAIMS, OPENAI);

      AiEngines payments = handler.handle(new ListAiEngines(PAYMENTS));
      AiEngines claims = handler.handle(new ListAiEngines(CLAIMS));

      assertEquals(Optional.of(OPENAI), payments.chosen());
      assertEquals(List.of(COPILOT, OPENAI), payments.engines().stream().map(enabled -> enabled.provider()).toList());
      assertEquals(Optional.empty(), claims.chosen());
      assertEquals(List.of(COPILOT), claims.engines().stream().map(enabled -> enabled.provider()).toList());
   }
}
