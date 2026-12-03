package io.github.qa.foundry.domain.traffic;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * How many spans the queue between the reception of exports and the keeping of
 * their exchanges holds at most (E2.1, §11 Scalabilité): beyond, the sender is
 * told to retry later.
 */
public record QueueCapacity(SpanCount spans) {
   /**
    * Whether an export of these spans enters the queue for this team space. An
    * empty queue takes any one export, however large, so that no export waits
    * forever; otherwise its spans must fit under the capacity with all those
    * queued, and under half of it with those its team space queued, its first
    * export too, so that one team cannot keep the others out (§11 Isolation).
    */
   public boolean admits(QueuedSpans queued, TeamSpaceId teamSpaceId, SpanCount arriving) {
      return queued.all().isNone()
            || queued.all().plus(arriving).within(spans) && queued.of(teamSpaceId).plus(arriving).within(spans.half());
   }
}
