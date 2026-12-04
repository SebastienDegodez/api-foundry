package io.github.qa.foundry.infrastructure.persistence.traffic;

import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.domain.traffic.QueueCapacity;
import io.github.qa.foundry.domain.traffic.QueuedSpans;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.Optional;

/**
 * The queue between the reception of exports and the keeping of their
 * exchanges, in the replica's memory (E2.1, §11 Scalabilité): first in first
 * out, an export admitted by the {@link QueueCapacity}
 * ({@code foundry.traffic.queue-spans}, 4 096 spans by default, one team space
 * at most half); safe for the receiver's threads.
 */
public final class InMemoryTrafficQueue implements TrafficQueue {
   private final QueueCapacity capacity;
   private final Deque<QueuedTraces> queued = new ArrayDeque<>();
   private QueuedSpans spans = QueuedSpans.none();

   public InMemoryTrafficQueue(QueueCapacity capacity) {
      this.capacity = capacity;
   }

   @Override
   public synchronized boolean offer(QueuedTraces traces) {
      if (!capacity.admits(spans, traces.teamSpaceId(), traces.spans().count())) {
         return false;
      }
      queued.addLast(traces);
      spans = spans.with(traces.teamSpaceId(), traces.spans().count());
      return true;
   }

   @Override
   public synchronized Optional<QueuedTraces> next() {
      Optional<QueuedTraces> oldest = Optional.ofNullable(queued.pollFirst());
      oldest.ifPresent(traces -> spans = spans.without(traces.teamSpaceId(), traces.spans().count()));
      return oldest;
   }

   /** The spans queued now, for the tests and the receiver's log. */
   synchronized QueuedSpans queued() {
      return spans;
   }
}
