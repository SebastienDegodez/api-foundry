package io.github.qa.foundry.application.feature.aioutputreuse;

import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.function.UnaryOperator;

/**
 * The AI outputs of the acceptance tests, in memory (internal gateway,
 * in-memory by policy), per team space, provider and API. The file store is
 * proven by FileAiOutputsTest and end to end by AiOutputReuseApiIT.
 */
final class InMemoryAiOutputs implements AiOutputs {
   private final Map<List<String>, WrittenAiOutputs> outputs = new HashMap<>();

   @Override
   public WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) {
      return outputs.getOrDefault(key(teamSpaceId, provider, api), WrittenAiOutputs.none());
   }

   @Override
   public void update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api,
         UnaryOperator<WrittenAiOutputs> change) {
      outputs.put(key(teamSpaceId, provider, api), change.apply(written(teamSpaceId, provider, api)));
   }

   private static List<String> key(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) {
      return List.of(teamSpaceId.value(), provider.identifier(), api.name().value(), api.version().value());
   }
}
