package io.github.qa.foundry.domain.traffic;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * How many spans the queue between the reception of exports and the keeping of
 * their exchanges holds at most (E2.1, §11 Scalabilité): beyond, the sender is
 * told to retry later.
 */
public record QueueCapacity(SpanCount spans) {
   /**
    * Whether an export of these spans enters the queue for this team space: its
    * spans fit under the capacity with all those queued, and under half of it with
    * those its team space queued, so that one team cannot keep the others out (§11
    * Isolation). An empty queue takes any one export, however large, so that no
    * export waits forever; a team space with nothing queued is held only to the
    * bound of all.
    */
   public boolean admits(QueuedSpans queued, TeamSpaceId teamSpaceId, SpanCount arriving) {
      return queued.all().takes(arriving, spans) && queued.of(teamSpaceId).takes(arriving, spans.half());
   }
}
