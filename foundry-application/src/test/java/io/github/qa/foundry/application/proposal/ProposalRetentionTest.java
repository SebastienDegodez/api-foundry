package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.proposal.command.ForgetExpiredProposals;
import io.github.qa.foundry.application.proposal.command.ForgetExpiredProposalsHandler;
import io.github.qa.foundry.application.proposal.port.KeptProposals;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Each team space forgets the proposals submitted before its own retention
 * (EP-008-S06 AC-03, PRD §11 Données, H3).
 */
class ProposalRetentionTest {
   private static final Instant NOW = Instant.parse("2026-12-05T09:00:00Z");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @Test
   void eachTeamSpaceForgetsWhatIsOlderThanItsOwnRetention() {
      Forgetting proposals = new Forgetting(List.of(PAYMENTS, CLAIMS));
      Map<TeamSpaceId, Duration> retentions = Map.of(PAYMENTS, Duration.ofDays(7), CLAIMS, Duration.ofDays(2));

      new ForgetExpiredProposalsHandler((teamSpace, now) -> now.minus(retentions.get(teamSpace)), proposals, () -> NOW)
            .handle(new ForgetExpiredProposals());

      assertEquals(
            List.of(PAYMENTS + " " + NOW.minus(Duration.ofDays(7)), CLAIMS + " " + NOW.minus(Duration.ofDays(2))),
            proposals.forgotten);
   }

   @Test
   void aTeamSpaceWhoseRetentionCannotBeReadDoesNotKeepTheOthersFromForgetting() {
      Forgetting proposals = new Forgetting(List.of(CLAIMS, PAYMENTS));

      new ForgetExpiredProposalsHandler((teamSpace, now) -> {
         if (teamSpace.equals(CLAIMS)) {
            throw new IllegalStateException("unreadable .foundry/config.yaml");
         }
         return now.minus(Duration.ofDays(7));
      }, proposals, () -> NOW).handle(new ForgetExpiredProposals());

      assertEquals(List.of(PAYMENTS + " " + NOW.minus(Duration.ofDays(7))), proposals.forgotten);
   }

   /** The team spaces holding proposals, and what was forgotten in each. */
   private static final class Forgetting implements KeptProposals {
      private final List<TeamSpaceId> teamSpaces;
      private final List<String> forgotten = new ArrayList<>();

      Forgetting(List<TeamSpaceId> teamSpaces) {
         this.teamSpaces = teamSpaces;
      }

      @Override
      public List<TeamSpaceId> teamSpaces() {
         return teamSpaces;
      }

      @Override
      public void forgetSubmittedBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
         forgotten.add(teamSpaceId + " " + oldestKept);
      }
   }
}
