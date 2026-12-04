package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import java.util.List;
import java.util.Optional;

/**
 * The AI engines of the instance behind the one gateway (E4.5): their enabled
 * engines together, and each question to the engine of its provider.
 */
public final class InstanceAiEngines implements AiEngine {
   private final List<AiEngine> engines;

   public InstanceAiEngines(List<AiEngine> engines) {
      this.engines = List.copyOf(engines);
   }

   @Override
   public List<EnabledEngine> enabled() {
      return engines.stream().flatMap(engine -> engine.enabled().stream()).toList();
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      return engines.stream().filter(
            engine -> engine.enabled().stream().anyMatch(enabled -> enabled.provider().equals(question.provider())))
            .findFirst().flatMap(engine -> engine.fill(question));
   }
}
