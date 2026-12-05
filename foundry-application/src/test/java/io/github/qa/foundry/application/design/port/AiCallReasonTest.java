package io.github.qa.foundry.application.design.port;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * Why an AI call was made, as the journal writes and reads it (E1.7, §11
 * Audit), and the store that keeps no AI output.
 */
class AiCallReasonTest {
   @Test
   void eachReasonIsReadBackFromTheTextTheJournalWrites() {
      assertEquals("unwritten-gaps", AiCallReason.UNWRITTEN_GAPS.text());
      assertEquals("requested-regeneration", AiCallReason.REQUESTED_REGENERATION.text());
      for (AiCallReason reason : AiCallReason.values()) {
         assertEquals(reason, AiCallReason.withText(reason.text()));
      }
   }

   @Test
   void aLineWithoutReasonOrWithAnotherOneIsACallAboutUnwrittenGaps() {
      assertEquals(AiCallReason.UNWRITTEN_GAPS, AiCallReason.withText(null));
      assertEquals(AiCallReason.UNWRITTEN_GAPS, AiCallReason.withText("later-reason"));
   }

   @Test
   void theStoreThatKeepsNothingAlwaysAnswersNoOutput() {
      AiOutputs none = AiOutputs.none();
      TeamSpaceId claims = new TeamSpaceId("claims-team");
      AiProvider copilot = new AiProvider("copilot-cli");
      ApiIdentity api = ApiIdentity.of("Claims API", "0.9");

      none.update(claims, copilot, api, current -> {
         throw new AssertionError("nothing is kept, nothing is changed");
      });

      assertEquals(List.of(), none.written(claims, copilot, api).operations());
   }
}
