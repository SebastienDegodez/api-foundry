package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import java.time.Instant;
import java.util.Set;

/**
 * The traffic each team space received, append-only and kept apart per team
 * space (§11 Isolation); never written to a repository (§11 Données).
 */
public interface ExchangeLog {
   void append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic);

   /** What the team space received, in arrival order. */
   TrafficHistory history(TeamSpaceId teamSpaceId);

   /** Forgets the team space's receptions older than that moment (§11 Données). */
   void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept);

   /** The team spaces it keeps traffic for. */
   Set<TeamSpaceId> teamSpaces();
}
