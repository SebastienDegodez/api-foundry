package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import java.net.URI;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;

/**
 * An OpenAI-compatible endpoint as an AI engine of the instance (E4.5),
 * provider {@code openai}.
 */
public final class OpenAiCompatibleEngine implements AiEngine {
   static final AiProvider PROVIDER = new AiProvider("openai");

   public OpenAiCompatibleEngine(URI url, String model, Optional<Path> keyFile, EnabledSpaces spaces, Duration timeout,
         int concurrentCalls) {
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
