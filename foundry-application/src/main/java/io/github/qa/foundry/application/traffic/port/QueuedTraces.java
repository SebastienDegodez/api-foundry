package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Spans;

/**
 * One export read and queued, not kept yet: its team space and its spans (E2.1,
 * §11 Scalabilité). Two exports are two entries of the queue, even when they
 * hold the same spans: it is equal only to itself.
 */
public final class QueuedTraces {
   private final TeamSpaceId teamSpaceId;
   private final Spans spans;

   public QueuedTraces(TeamSpaceId teamSpaceId, Spans spans) {
      this.teamSpaceId = teamSpaceId;
      this.spans = spans;
   }

   public TeamSpaceId teamSpaceId() {
      return teamSpaceId;
   }

   public Spans spans() {
      return spans;
   }
}
