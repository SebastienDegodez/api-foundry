package io.github.qa.foundry.app.aiproviders;

import io.github.qa.foundry.app.shared.DecisionDirectories;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.Map;

/**
 * The OpenAI-compatible endpoint simulated by Microcks
 * ({@link OpenAiSimulation}) with a decisions directory of its own, so that the
 * AI outputs and the journal of {@value OpenAiSimulation#SPACE} that
 * AiOutputReuseApiIT reads are its own, never those another test wrote (E1.7).
 */
public final class AiOutputReuseSimulation implements QuarkusTestResourceLifecycleManager {
   private static Path decisions;

   @Override
   public Map<String, String> start() {
      decisions = Path.of(DecisionDirectories.fresh("ai-output-reuse"));
      Map<String, String> settings = new HashMap<>(new OpenAiSimulation().start());
      settings.put("foundry.decisions.directory", decisions.toString());
      return settings;
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }

   /** The decisions directory of the application under test. */
   static Path decisions() {
      return decisions;
   }
}
