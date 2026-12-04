package io.github.qa.foundry.app.aiproviders;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.net.URI;
import java.nio.file.Path;
import java.util.Map;

/**
 * An OpenAI-compatible endpoint simulated by a real Microcks in a container
 * (PRD §11 Tests): the contract {@code openai/openai-ai-engine.yaml} is
 * imported once into the shared open Microcks ({@link MicrocksHolder}) and
 * Foundry's OpenAI-compatible engine is pointed at its mock, model
 * {@value #MODEL}, enabled for the team space {@value #SPACE} only, as the
 * administrator would (E4.5). No hand-made server, no provider: every answer is
 * Microcks', and the request's model picks it (its JSON_BODY dispatcher). A
 * second contract, {@code openai-ai-engine-slow.yaml}, answers three seconds
 * late; a third, {@code openai-ai-engine-keyed.yaml}, answers only the request
 * whose Authorization header carries the key {@value #KEY} (its SCRIPT
 * dispatcher), 401 otherwise.
 */
public final class OpenAiSimulation implements QuarkusTestResourceLifecycleManager {
   public static final String SERVICE = "OpenAI-compatible AI engine";
   public static final String SLOW_SERVICE = "OpenAI-compatible AI engine slow";
   public static final String KEYED_SERVICE = "OpenAI-compatible AI engine keyed";
   /** The only key the keyed service accepts, as « Bearer simulated-key ». */
   public static final String KEY = "simulated-key";
   public static final String VERSION = "1.0.0";
   public static final String MODEL = "gpt-4o-mini";
   public static final String SPACE = "openai-team";
   private static final Path CONTRACTS = Path.of("src/test/resources/openai");

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.ai.openai.url", url(SERVICE).toString(), "foundry.ai.openai.model", MODEL,
            "foundry.ai.openai.spaces", SPACE);
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }

   /** The base URL of the simulated endpoint of this service, imported once. */
   public static URI url(String service) {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      SharedContainers.once("openai-simulation.imported", () -> {
         try {
            microcks.importAsMainArtifact(CONTRACTS.resolve("openai-ai-engine.yaml").toFile());
            microcks.importAsMainArtifact(CONTRACTS.resolve("openai-ai-engine-slow.yaml").toFile());
            microcks.importAsMainArtifact(CONTRACTS.resolve("openai-ai-engine-keyed.yaml").toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the OpenAI simulation into Microcks", e);
         }
      });
      // Microcks names the API in the path with « + » between words.
      return URI.create(microcks.getRestMockEndpoint(service, VERSION).replace(" ", "+"));
   }
}
