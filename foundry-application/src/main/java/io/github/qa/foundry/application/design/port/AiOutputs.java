package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The AI outputs a team space has written, per provider and API (E1.7, 2nd
 * sentence; §11 Isolation): what its AI answered about each operation, so that
 * a later generation takes it again instead of asking the AI again.
 */
public interface AiOutputs {
   /** The outputs written for this API by this provider; none when none is. */
   WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api);

   /** Keeps these outputs in place of the former ones of this API and provider. */
   void write(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api, WrittenAiOutputs outputs);

   /**
    * Outputs never kept: every generation asks the AI, as an instance without
    * store.
    */
   static AiOutputs none() {
      return new AiOutputs() {
         @Override
         public WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api) {
            return WrittenAiOutputs.none();
         }

         @Override
         public void write(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api, WrittenAiOutputs outputs) {
            // Nothing is kept.
         }
      };
   }
}
