package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.function.UnaryOperator;

/**
 * The AI outputs a team space has written, per provider and API (E1.7, 2nd
 * sentence; §11 Isolation): what its AI answered about each operation, so that
 * a later generation takes it again instead of asking the AI again.
 */
public interface AiOutputs {
   /** The outputs written for this API by this provider; none when none is. */
   WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api);

   /**
    * Keeps the outputs this change makes of the current ones of this API and
    * provider, read again at once so that two generations never lose each other's
    * outputs.
    */
   void update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, UnaryOperator<WrittenAiOutputs> change);

   /**
    * Outputs never kept: every generation asks the AI, as an instance without
    * store.
    */
   static AiOutputs none() {
      return new AiOutputs() {
         @Override
         public WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) {
            return WrittenAiOutputs.none();
         }

         @Override
         public void update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api,
               UnaryOperator<WrittenAiOutputs> change) {
            // Nothing is kept.
         }
      };
   }
}
