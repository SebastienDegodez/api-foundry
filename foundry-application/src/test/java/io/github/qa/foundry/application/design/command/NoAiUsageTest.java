package io.github.qa.foundry.application.design.command;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The journal of an instance that enables no engine, such as the CLI (§11
 * Audit): a call is never refused, so a generation is never kept from its
 * values, and nothing is ever read back.
 */
class NoAiUsageTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @Test
   void neverRefusesACallAndHoldsNone() {
      NoAiUsage journal = new NoAiUsage();
      List<AiCallEntry> read = new ArrayList<>();

      assertTrue(journal.record(PAYMENTS, new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling",
            "POST /pastry request.body.price (price)", new AiScore(1, 1))));
      assertTrue(journal.read(PAYMENTS, Instant.MIN, read::add));
      assertEquals(List.of(), read);
      assertEquals(List.of(), journal.teamSpaces());
   }
}
