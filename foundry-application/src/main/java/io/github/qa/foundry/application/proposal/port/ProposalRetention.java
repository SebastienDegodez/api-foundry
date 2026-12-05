package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;

/**
 * How long a team space keeps its proposals: its retention (PRD §11 Données,
 * H3, 7 days unless its team sets another), since a proposal holds values read
 * from its traffic.
 */
public interface ProposalRetention {
   /** The oldest submission the team space still keeps at that time. */
   Instant oldestKept(TeamSpaceId teamSpaceId, Instant now);
}
