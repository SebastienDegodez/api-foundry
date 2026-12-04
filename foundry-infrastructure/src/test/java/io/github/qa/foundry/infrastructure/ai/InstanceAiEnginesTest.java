package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.port.EngineConnection;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The engines of the instance behind the one gateway (E4.5, story #57): all
 * their enabled engines, each question to the engine of its provider only.
 */
class InstanceAiEnginesTest {
   private static final AiProvider COPILOT = new AiProvider("copilot-cli");
   private static final AiProvider OPENAI = new AiProvider("openai");

   @Test
   void listsTheEnginesOfEveryAdapterAndAsksOnlyTheOneOfTheProvider() {
      InstanceAiEngines engines = new InstanceAiEngines(List.of(engine(COPILOT, "gpt-4.1"),
            engine(new AiProvider("unused"), "none"), engine(OPENAI, "gpt-4o-mini")));

      assertEquals(List.of(COPILOT, new AiProvider("unused"), OPENAI),
            engines.enabled().stream().map(EnabledEngine::provider).toList());
      assertEquals("gpt-4o-mini", engines.fill(new AiQuestion(OPENAI, List.of())).orElseThrow().model());
      assertEquals("gpt-4.1", engines.fill(new AiQuestion(COPILOT, List.of())).orElseThrow().model());
      assertEquals(Optional.empty(), engines.fill(new AiQuestion(new AiProvider("local"), List.of())));
   }

   private static AiEngine engine(AiProvider provider, String model) {
      return new AiEngine() {
         @Override
         public List<EnabledEngine> enabled() {
            return List.of(new EnabledEngine(provider, model, EnabledSpaces.every(), new EngineConnection("", "")));
         }

         @Override
         public Optional<AiAnswer> fill(AiQuestion question) {
            return Optional.of(new AiAnswer(model, List.of()));
         }
      };
   }
}
