package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;

/** GitHub Copilot CLI as the AI engine of the instance (E4.5). */
public final class CopilotCliEngine implements AiEngine {
   private final Path command;
   private final String model;

   public CopilotCliEngine(Path command, String model, Duration timeout) {
      this.command = command;
      this.model = model;
   }

   @Override
   public List<EnabledEngine> enabled() {
      return List.of();
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      return Optional.empty();
   }
}
