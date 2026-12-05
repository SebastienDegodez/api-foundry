package io.github.qa.foundry.app.design;

import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.design.query.ListAiProvidersHandler;
import io.github.qa.foundry.application.design.query.ListAiUsageHandler;
import io.github.qa.foundry.infrastructure.ai.ConfiguredSpaces;
import io.github.qa.foundry.infrastructure.ai.CopilotCliEngine;
import io.github.qa.foundry.infrastructure.ai.InstanceAiEngines;
import io.github.qa.foundry.infrastructure.ai.OpenAiCompatibleEngine;
import io.github.qa.foundry.infrastructure.persistence.design.FileAiOutputs;
import io.github.qa.foundry.infrastructure.persistence.design.FileAiUsageJournal;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.net.URI;
import java.nio.file.Path;
import java.time.Clock;
import java.time.Duration;
import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the AI providers (E4.5, §11 Audit): the engines the
 * instance's settings enable, each for the team spaces they name, behind the
 * one {@link AiEngine} gateway, and the journal of their calls, one file per
 * team space under {@code foundry.decisions.directory}, and the AI outputs they
 * wrote, taken again until a person asks for new ones (E1.7).
 */
@Singleton
public class AiWiring {
   private static final String COPILOT_SPACES = "foundry.ai.copilot-cli.spaces";
   private static final String OPENAI_SPACES = "foundry.ai.openai.spaces";

   /**
    * The engines the instance enables: GitHub Copilot CLI when its executable can
    * be run and its model is configured, at most {@code concurrent-runs} runs at
    * once; an OpenAI-compatible endpoint when its URL and model are configured,
    * serving no team space until its spaces are named ({@code *} for every one:
    * deny by default, as the repository bindings).
    */
   @Produces
   @Singleton
   AiEngine aiEngine(@ConfigProperty(name = "foundry.ai.copilot-cli.command") Optional<Path> command,
         @ConfigProperty(name = "foundry.ai.copilot-cli.model") Optional<String> model,
         @ConfigProperty(name = "foundry.ai.copilot-cli.timeout", defaultValue = "60s") Duration timeout,
         @ConfigProperty(name = "foundry.ai.copilot-cli.concurrent-runs", defaultValue = "2") int concurrentRuns,
         @ConfigProperty(name = COPILOT_SPACES, defaultValue = "*") String copilotSpaces,
         @ConfigProperty(name = "foundry.ai.openai.url") Optional<URI> openAiUrl,
         @ConfigProperty(name = "foundry.ai.openai.model") Optional<String> openAiModel,
         @ConfigProperty(name = "foundry.ai.openai.key-path") Optional<Path> openAiKey,
         @ConfigProperty(name = OPENAI_SPACES) Optional<String> openAiSpaces,
         @ConfigProperty(name = "foundry.ai.openai.timeout", defaultValue = "30s") Duration openAiTimeout,
         @ConfigProperty(name = "foundry.ai.openai.concurrent-calls", defaultValue = "4") int openAiCalls) {
      CopilotCliEngine copilot = new CopilotCliEngine(command.orElse(null), model.orElse(null), timeout, concurrentRuns,
            System.getenv(), ConfiguredSpaces.of(COPILOT_SPACES, copilotSpaces));
      List<AiEngine> openAi = openAiUrl
            .map(url -> List.<AiEngine>of(new OpenAiCompatibleEngine(url, openAiModel.orElse(null), openAiKey,
                  ConfiguredSpaces.of(OPENAI_SPACES, openAiSpaces.orElse("")), openAiTimeout, openAiCalls)))
            .orElse(List.of());
      return new InstanceAiEngines(Stream.concat(Stream.of(copilot), openAi.stream()).toList());
   }

   @Produces
   @Singleton
   AiUsageJournal aiUsageJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileAiUsageJournal(directory, Clock.systemUTC());
   }

   /**
    * The AI outputs each team space has written, under
    * {@code foundry.decisions.directory}, taken again by every replica (E1.7).
    */
   @Produces
   @Singleton
   AiOutputs aiOutputs(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileAiOutputs(directory);
   }

   @Produces
   @Singleton
   ListAiProvidersHandler listAiProviders(AiEngine engine) {
      return new ListAiProvidersHandler(engine);
   }

   @Produces
   @Singleton
   ListAiUsageHandler listAiUsage(AiUsageJournal journal) {
      return new ListAiUsageHandler(journal);
   }
}
