package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import java.util.List;
import java.util.Optional;

/**
 * The AI engine of an instance that enables none, such as the CLI: it never
 * answers, so every generation is the one without AI (E4.5).
 */
final class NoAiEngine implements AiEngine {
   @Override
   public List<EnabledEngine> enabled() {
      return List.of();
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      return Optional.empty();
   }
}
