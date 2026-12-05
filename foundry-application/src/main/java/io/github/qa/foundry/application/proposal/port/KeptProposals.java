package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;

/**
 * The proposals a store keeps beyond the process, as their retention sees them
 * (EP-008-S06, PRD §11 Données, H3): which team spaces hold some, and
 * forgetting those submitted before a time.
 */
public interface KeptProposals {
   List<TeamSpaceId> teamSpaces();

   /** Forgets the proposals of that team space submitted before that time. */
   void forgetSubmittedBefore(TeamSpaceId teamSpaceId, Instant oldestKept);
}
